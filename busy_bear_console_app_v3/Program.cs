using System;
using System.Collections.Generic;
using System.Data.SqlClient;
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



// FIRST DAY OF SCHOOL: September 2, 2025
// FIRST DAY OF SCHOOL: Augutst 25, 2026

namespace busy_bear_console_app_v3
{
    internal class Program
    {
        static void Main(string[] args)
        {
            PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;
            var culture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;

            PdfSharp.Fonts.GlobalFontSettings.UseWindowsFontsUnderWindows = true;

            try
            {
                string connectionString = 
                    Environment.GetEnvironmentVariable("BUSYBEAR_SQL_CONNECTION")
                    ?? throw new InvalidOperationException(
                    "Environment variable BUSYBEAR_SQL_CONNECTION is not set.");

                string attendancePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "anon_att_test_v3.csv");
                string gradePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "anon_grd_test_v3.csv");
                string schedulePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "anon_sch_test_v3.csv");
                string advisorPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "anon_advisor_test_v3.csv");

                string totalAbsencesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "anon_tot_abs_test_v3.csv");

                // THE THREE BELOW HERE ARE WHAT TO USE WHEN TESTING
                //string attendancePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "Test", "anon_att_test_v3.csv");
                //string gradePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "Test", "anon_grd_test_v3.csv");
                //string schedulePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "Test", "anon_sch_test_v3.csv");
                //string advisorPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "Test", "anon_advisor_test_v3.csv");

                //string attendancePath = "anon_att_test_v3.csv";
                //string gradePath = "anon_grd_test_v3.csv";
                //string schedulePath = "anon_sch_test_v3.csv";

                //string attendancePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data", "LR Att Data Jun.csv");
                //string attendancePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Data", "LR Logo.jpg");
                //string gradePath = "LR Grade Data Jun.csv";
                //string schedulePath = "LR Sched Data Jun.csv";

                // Parse the csv files
                var studentsX = CsvImporter.ParseStudents(gradePath);
                var attendanceRecords = CsvImporter.ParseAttendanceCsv(attendancePath);
                var gradeRecords = CsvImporter.ParseGradeCsv(gradePath);
                var scheduleRecords = CsvImporter.ParseScheduleCsv(schedulePath);
                var advisors = CsvImporter.LoadAdvisorMap(advisorPath);

                var studentTotalAbsences = CsvImporter.ParseTotalAbsences(totalAbsencesPath);

                foreach (var s in studentsX)
                {
                    if (advisors.TryGetValue(s.StudentId, out var info))
                    {
                        s.AdvisorId = info.AdvisorId;
                        s.AdvisorName = string.IsNullOrWhiteSpace(info.AdvisorName) ? null : info.AdvisorName;
                    }
                }

                // Upload to SQL Server
                SqlServerUploader.UploadStudents(connectionString, studentsX);
                SqlServerUploader.UploadAttendance(connectionString, attendanceRecords);
                SqlServerUploader.UploadGrades(connectionString, gradeRecords);
                SqlServerUploader.UploadSchedules(connectionString, scheduleRecords);

                // Randomly update their total absences
                SqlServerUploader.UpdateStudentAbsences(connectionString, studentTotalAbsences);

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

                Console.WriteLine("Data import completed successfully.");

                if (OperatingSystem.IsWindows())
                {
                    Console.Beep(800, 300);
                    Console.Beep(1000, 300);
                    Console.Beep(1200, 500);
                }
                
                Console.WriteLine("Press Enter to exit...");
                Console.ReadLine();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Fatal error in main workflow: {ex.Message}");
                Console.ReadLine();
            }


            #region
            //var gradeTest = "Anon Simple Dump Grades.csv";
            //GradeTest.ParseAndPrintStudentInfo(gradeTest);

            //var absencesByDay = Helper.GetDailyAbsencesForStudent(targetStudentId, allAttendance);
            #endregion





            // Absences by day for a student
            //Console.WriteLine($"\nAbsences for Student ID {targetStudentId}:");
            //foreach ( var entry in absencesByDay.OrderBy(e => e.Key)) 
            //{
            //    Console.WriteLine($"{entry.Key:MM/dd/yyy} - {entry.Value} absences");
            //}

            // Group absences by week ending Friday for a student
            //var rawGrouped = absencesByDay
            //    .GroupBy(entry =>
            //    {
            //        var date = entry.Key;
            //        int diff = (int)date.DayOfWeek;
            //        return date.AddDays(-diff + 5).Date; // Get Friday of that week
            //    })
            //    .ToDictionary(g => g.Key, g => g.Sum(x => x.Value));

            //// Determine full range of Fridays
            //var minDate = absencesByDay.Keys.Min();
            //var maxDate = absencesByDay.Keys.Max();
            //int startOffset = (int)DayOfWeek.Friday - (int)minDate.DayOfWeek;
            //if (startOffset < 0) startOffset += 7;
            //var firstFriday = minDate.AddDays(startOffset).Date;

            //var allFridays = new List<DateTime>();
            //for (var d = firstFriday; d <= maxDate; d = d.AddDays(7))
            //{
            //    allFridays.Add(d);
            //}

            //// Fill in missing weeks with 0
            //var absencesByWeek = allFridays
            //    .ToDictionary(f => f, f => rawGrouped.ContainsKey(f) ? rawGrouped[f] : 0);

            //// Output
            //Console.WriteLine($"\nWeekly Absences for Student ID {targetStudentId}:");
            //foreach (var week in absencesByWeek)
            //{
            //    Console.WriteLine($"Week ending {week.Key:MM/dd/yyyy} — {week.Value} absences");
            //}

            //int totalAbsences = absencesByWeek.Sum(kvp => kvp.Value);
            //Console.WriteLine($"\nTotal absences: {totalAbsences}");
            //Console.ReadLine();

            // Derive student list from CSVs (this assumes you merge all into one unique list)
            //var students = attendanceRecords.Select(a => a.StudentId)
            //    .Union(gradeRecords.Select(g => g.StudentId))
            //    .Union(scheduleRecords.Select(s => s.StudentId))
            //    .Distinct()
            //    .Select(id => new Student
            //    {
            //        StudentId = id,
            //        FirstName = "FName" + id,
            //        LastName = "LName" + id,
            //        GradeLevel = 10
            //    }).ToList();
        }
    }
}
