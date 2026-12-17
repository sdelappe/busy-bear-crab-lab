using System;
using System.Collections.Generic;
using System.IO;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using OxyPlot;
using OxyPlot.Series;
using OxyPlot.ImageSharp;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;

// Notes 6/30/2025
// Student reflection on previous attendance - a feature to be added to the app
// * In Sep student will look at their att from last year w/ total # of days missed, absentee percentage, breakdown of reasons, etc.
// * Monthly profiles will include absentee rate or days missed, and reasons for absences, unexcused vs excused
// On advisor coversheets in the report, include a list of their students who are chronically absent

// Notes 7/2/2025
// The attendance chart image needs to be cropped(?) or shifted upward
// There is a weird amount of white space that doesn't seem to be coming from padding or margin or anything else
// Spent too much time on it today, need to move on, not a major issue, just a waste of white space

// Notes 7/3/205
// When using the app month over month, there are grades that spill over, repeats or carry-overs from S1, not sure
// Need to fix how the minDate and maxDate are set for attendance chart
// I think the grade issue is partially a result of the data mining pulling grades from god knows where
// Time to start thinking about a web model?
// Time to research cloud upload

// Notes 10/6/2025
// The app is mostly working. It is parsing the csv files correctly, uploading and pulling from the database correctly, and producing
// the pdf report as it should. Even sorted by advisor.
// I need to get the app to use the flex report to ensure the grades are accurate, however the flex report doesn't have student IDs on it.
// I also need to add an advisor table to the database to clean it up. Currently the advisor is getting added directly to the student table.
// VERY happy that I can use the app to generate the report though, wow!

// Notes 10/22/2025
// I need to delete the entire database everytime I run the reports otherwise the periods are duplicated in the schedule table in the database
// Need to clean up the PdfGenerator class

// Notes 5/31/2026
// To get the Total Absences report, open the Chronic Absence Report under Office > Attendance Reports in Skyward
// Update the end date to the current date
// Only the Excused and Unexcused absence types should be selected, not the tardies or the Other types. This will vary by school
// Run the report, convert to excel, then get rid of all columns except for the name and days absent

// Notes 12/10/2026
// Removed legacy code and replaced it with cleaner versions. Added logging and better error handling.



// FIRST DAY OF SCHOOL: September 2, 2025
// FIRST DAY OF SCHOOL: Augutst 25, 2026

namespace busy_bear_console_app_v3
{
    internal class Program
    {
        // Wait for Enter only when a person is running the app interactively.
        static void PauseIfInteractive()
        {
            if (!Console.IsInputRedirected && Environment.GetEnvironmentVariable("BUSYBEAR_NO_PAUSE") != "1")
            {
                Console.WriteLine("Press Enter to exit...");
                Console.ReadLine();
            }
        }

        // Any failed record makes the run report failure.
        internal static int ExitCodeFor(ErrorLog errors) => errors.HasErrors ? 1 : 0;
        static int Main(string[] args)
        {
            if (OperatingSystem.IsWindows() && Environment.GetEnvironmentVariable("BUSYBEAR_BUNDLED_FONTS") != "1")
            {
                PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            }
            else
            {
                PdfSharp.Fonts.GlobalFontSettings.FontResolver = new BundledFontResolver();
            }
            var culture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;


            try
            {
                string connectionString = 
                    Environment.GetEnvironmentVariable("BUSYBEAR_SQL_CONNECTION")
                    ?? throw new InvalidOperationException(
                    "Environment variable BUSYBEAR_SQL_CONNECTION is not set.");

                // Where input CSVs come from: BUSYBEAR_DATA_DIR if set, otherwise Assets\Data next to the app
                var dataDir = Environment.GetEnvironmentVariable("BUSYBEAR_DATA_DIR");
                if (string.IsNullOrWhiteSpace(dataDir))
                {
                    dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data");
                }

                string attendancePath = Path.Combine(dataDir, "anon_att_test_v3.csv");
                string gradePath = Path.Combine(dataDir, "anon_grd_test_v3.csv");
                string schedulePath = Path.Combine(dataDir, "anon_sch_test_v3.csv");
                string advisorPath = Path.Combine(dataDir, "anon_advisor_test_v3.csv");
                string totalAbsencesPath = Path.Combine(dataDir, "anon_tot_abs_test_v3.csv");

                var errors = new ErrorLog();
                var importId = Guid.NewGuid();   // identifies this run's rows
                bool allowLargeDelete = Environment.GetEnvironmentVariable("BUSYBEAR_ALLOW_LARGE_DELETE") == "1";

                // Parse the csv files. Attendance and schedules track their own errors,
                // because rows are only removed from those tables when their export was clean.
                var studentsX = CsvImporter.ParseStudents(gradePath, errors);

                int errorsBefore = errors.Count;
                var attendanceRecords = CsvImporter.ParseAttendanceCsv(attendancePath, errors);
                bool attendanceHadErrors = errors.Count > errorsBefore;

                var gradeRecords = CsvImporter.ParseGradeCsv(gradePath, errors);

                errorsBefore = errors.Count;
                var scheduleRecords = CsvImporter.ParseScheduleCsv(schedulePath, errors);
                bool schedulesHadErrors = errors.Count > errorsBefore;

                var advisors = CsvImporter.LoadAdvisorMap(advisorPath, errors);
                var studentTotalAbsences = CsvImporter.ParseTotalAbsences(totalAbsencesPath, errors);

                foreach (var s in studentsX)
                {
                    if (advisors.TryGetValue(s.StudentId, out var info))
                    {
                        s.AdvisorId = info.AdvisorId;
                        s.AdvisorName = string.IsNullOrWhiteSpace(info.AdvisorName) ? null : info.AdvisorName;
                    }
                }

                // Upload to SQL Server
                SqlServerUploader.UploadStudents(connectionString, studentsX, errors);

                errorsBefore = errors.Count;
                SqlServerUploader.UploadAttendance(connectionString, attendanceRecords, importId, errors);
                attendanceHadErrors |= errors.Count > errorsBefore;

                SqlServerUploader.UploadGrades(connectionString, gradeRecords, errors);

                errorsBefore = errors.Count;
                SqlServerUploader.UploadSchedules(connectionString, scheduleRecords, importId, errors);
                schedulesHadErrors |= errors.Count > errorsBefore;

                // Update each student's total absences (matched by name)
                SqlServerUploader.UpdateStudentAbsences(connectionString, studentTotalAbsences, errors);

                // Attendance and schedules mirror their export: remove rows this import didn't see, when it's safe.
                StaleRowCleanup.Run(connectionString, "AttendanceRecords", "Attendance", attendanceRecords.Count,
                    attendanceHadErrors, importId, allowLargeDelete, errors);
                StaleRowCleanup.Run(connectionString, "ScheduleRecords", "Schedules", scheduleRecords.Count,
                    schedulesHadErrors, importId, allowLargeDelete, errors);

                // Load updated data back from SQL Server
                var allStudents = SqlServerUploader.LoadStudents(connectionString);
                var allGrades = SqlServerUploader.LoadGrades(connectionString);
                var allAttendance = SqlServerUploader.LoadAttendance(connectionString);
                var allSchedules = SqlServerUploader.LoadSchedules(connectionString);



                // Create reports folder: BUSYBEAR_OUTPUT_DIR if set, otherwise Desktop\Reports as before
                var baseOutputDir = Environment.GetEnvironmentVariable("BUSYBEAR_OUTPUT_DIR");
                if (string.IsNullOrWhiteSpace(baseOutputDir))
                {
                    baseOutputDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Reports");
                }
                var dateFolder = DateTime.Now.ToString("yyyyMMdd");
                var reportsFolder = Path.Combine(baseOutputDir, dateFolder);
                Directory.CreateDirectory(reportsFolder);

                // Generate PDF reports
                //PdfGenerator.GenerateReports(allStudents, allGrades, allAttendance, allSchedules, reportsFolder);
                PdfGenTesting.GenerateReports(allStudents, allGrades, allAttendance, allSchedules, reportsFolder);

                // Summary. Reports are generated from the good data either way,
                // but any failed record makes the run exit with 1.
                if (errors.HasErrors)
                {
                    Console.WriteLine();
                    Console.WriteLine($"Completed with {errors.Count} error(s):");
                    foreach (var message in errors.Errors)
                    {
                        Console.WriteLine($"  - {message}");
                    }

                    if (OperatingSystem.IsWindows())
                    {
                        Console.Beep(1200, 300);
                        Console.Beep(1000, 300);
                        Console.Beep(800, 300);
                    }
                }
                else
                {
                    Console.WriteLine("Data import completed successfully.");

                    if (OperatingSystem.IsWindows())
                    {
                        Console.Beep(800, 300);
                        Console.Beep(1000, 300);
                        Console.Beep(1200, 500);
                    }
                }

                PauseIfInteractive();
                return ExitCodeFor(errors);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fatal error in main workflow: {ex.Message}");
                PauseIfInteractive();
                return 1;
            }


            #region
            //var gradeTest = "Anon Simple Dump Grades.csv";
            //GradeTest.ParseAndPrintStudentInfo(gradeTest);

            
            #endregion





            
        }
    }
}
