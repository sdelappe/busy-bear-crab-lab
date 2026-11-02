//using MigraDoc.DocumentObjectModel.Tables;
//using MigraDoc.DocumentObjectModel;
//using MigraDoc.Rendering;
//using OxyPlot.Axes;
//using OxyPlot.ImageSharp;
//using OxyPlot.Series;
//using OxyPlot;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using OxyPlot.Annotations;
//using MigraDoc.DocumentObjectModel.Shapes;

//namespace busy_bear_console_app_v3
//{
//    internal class PdfGenTesting
//    {
//        public static void GenerateReports(
//        List<Student> students,
//        List<GradeRecord> grades,
//        List<AttendanceRecord> attendance,
//        List<ScheduleRecord> schedules,
//        string outputFolder)
//        {
//            var document = new Document();
//            var tempImagePaths = new List<string>();

//            var excludedAdvisors = new HashSet<int> { 23, 24, 25, 26, 98 };
//            students = students.Where(s => !s.AdvisorId.HasValue || !excludedAdvisors.Contains(s.AdvisorId.Value)).ToList();

//            var grouped = students
//                .OrderBy(s => s.AdvisorId ?? int.MaxValue)
//                .ThenBy(s => s.LastName).ThenBy(s => s.FirstName)
//                .GroupBy(s => s.AdvisorId);

//            foreach (var group in grouped)
//            {
//                AddAdvisorCoverPage(document, advisorName: group.FirstOrDefault()?.AdvisorName);

//                foreach (var student in group)
//                {
//                    try
//                    {

//                        var section = document.AddSection();

//                        //                        // Header: Student name (left) and logo (right)
//                        var headerTable = section.AddTable();
//                        headerTable.Borders.Visible = false;
//                        headerTable.AddColumn("15cm"); // Name column
//                        headerTable.AddColumn("2cm");  // Logo column

//                        var headerRow = headerTable.AddRow();

//                        // Left Cell: Student name
//                        var nameCell = headerRow.Cells[0];
//                        var namePara = nameCell.AddParagraph($"{student.FirstName} {student.LastName}");
//                        namePara.Format.Font.Size = 22;
//                        namePara.Format.Font.Bold = true;

//                        // Right Cell: Logo
//                        var logoCell = headerRow.Cells[1];
//                        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "LR Logo.jpg");


//                        if (File.Exists(logoPath))
//                        {
//                            var logo = logoCell.AddImage(logoPath);
//                            logo.Width = "2cm";
//                            logo.Height = "2cm";
//                            logo.LockAspectRatio = true;
//                            logoCell.Format.Alignment = ParagraphAlignment.Right;
//                        }
//                        else
//                        {
//                            logoCell.AddParagraph(""); // Empty space if logo missing
//                        }

                        //// ***ATTENDANCE CHART***
                        //var studentAttendance = attendance
                        //    .Where(a => a.StudentId == student.StudentId && (a.Type == "Excused" || a.Type == "Unexcused")).ToList();

                        //                        //if (!studentAttendance.Any())
                        //                        //{
                        //                        //    AddNoAttendanceSection(document, student);
                        //                        //}

                        //                        //var minDate = studentAttendance.Any() ? studentAttendance.Min(a => a.Date) : DateTime.Now.AddMonths(-1); // needs to be changed to start of the school year
                        //var minDate = new DateTime(2025, 9, 2);
                        //                        //var maxDate = DateTime.Now; // needs to be changed to the most recent date in the database, not the current date
                        //var maxDate = new DateTime(2026, 6, 12);

                        //                        // NEW TEST
                        //                        //var minDateRaw = studentAttendance.Min(a => a.Date).Date;
                        //                        //var maxDateRaw = studentAttendance.Max(a => a.Date).Date;

                        //                        //int startOffset = ((int)DayOfWeek.Friday - (int)minDateRaw.DayOfWeek + 7) % 7;
                        //                        //var firstFriday = minDateRaw.AddDays(startOffset);
                        //                        //int endOffset = ((int)maxDateRaw.DayOfWeek - (int)DayOfWeek.Friday + 7) % 7;
                        //                        //var lastFriday = maxDateRaw.AddDays(-endOffset);

                        //                        //int startOffset = (int)DayOfWeek.Friday - (int)minDate.DayOfWeek;
                        //                        //if (startOffset < 0) startOffset += 7;
                        //                        //var firstFriday = minDate.AddDays(startOffset).Date;

                        //                        //if (firstFriday > lastFriday)
                        //                        //{
                        //                        //    AddNoAttendanceSection(document, student);
                        //                        //}

                        //                        //var allFridays = new List<DateTime>();
                        //                        //for (var d = firstFriday; d <= maxDateRaw; d = d.AddDays(7))
                        //                        //    allFridays.Add(d);

                        //var allFridays = new List<DateTime>();
                        //for (var d = minDate.AddDays(((int)DayOfWeek.Friday - (int)minDate.DayOfWeek + 7) % 7); d <= maxDate; d = d.AddDays(7))
                        //{
                        //    allFridays.Add(d.Date);
                        //}

                        //var rawGrouped = studentAttendance
                        //    .GroupBy(a => a.Date.AddDays((int)DayOfWeek.Friday - (int)a.Date.DayOfWeek).Date)
                        //    .ToDictionary(g => g.Key, g => g.Count());

                        //var absencesByWeek = allFridays.ToDictionary(f => f, f => rawGrouped.ContainsKey(f) ? rawGrouped[f] : 0);

                        //var plot = new PlotModel
                        //{
                        //    Padding = new OxyThickness(0, 0, 0, 0),
                        //};
                        //plot.Title = null;
                        //plot.TitlePadding = 0;
                        //plot.Axes.Add(new LinearAxis
                        //{
                        //    Position = AxisPosition.Left,
                        //    Minimum = 0,
                        //    Maximum = 35,
                        //    MajorStep = 5,
                        //    Title = "Number of Missed Classes per Week",
                        //    MajorGridlineStyle = OxyPlot.LineStyle.Solid, // added OxyPlot.
                        //    MajorGridlineColor = OxyColors.Gray,
                        //    MajorGridlineThickness = 0.5
                        //});
                        //var categoryAxis = new CategoryAxis
                        //{
                        //    Position = AxisPosition.Bottom,
                        //    Title = "Week Ending (Friday)",
                        //    Angle = -90
                        //};
                        //foreach (var date in absencesByWeek.Keys)
                        //{
                        //    categoryAxis.Labels.Add(date.ToString("M/d/yyyy"));
                        //}
                        //plot.Axes.Add(categoryAxis);

                        //// Formatting the chart line
                        //var series = new LineSeries
                        //{
                        //    Color = OxyColor.Parse("#4285f4"),
                        //    MarkerType = MarkerType.Circle,
                        //    MarkerSize = 4,
                        //    MarkerStroke = OxyColor.Parse("#4285f4"),
                        //    MarkerFill = OxyColor.Parse("#4285f4")
                        //};

                        //int index = 0;
                        //foreach (var kvp in absencesByWeek)
                        //{
                        //    series.Points.Add(new DataPoint(index++, kvp.Value));
                        //}
                        //plot.Series.Add(series);


                        //var chronicAbsenceLine = new LineAnnotation
                        //{
                        //    Type = LineAnnotationType.Horizontal,
                        //    Y = 3.5,
                        //    Color = OxyColors.Red,
                        //    LineStyle = OxyPlot.LineStyle.Dash // added OxyPlot.
                        //};
                        //plot.Annotations.Add(chronicAbsenceLine);

                        //var tempImagePath = Path.Combine(Path.GetTempPath(), $"chart_{student.StudentId}_{DateTime.Now.Ticks}.png");
                        //tempImagePaths.Add(tempImagePath);

                        //try
                        //{
                        //    var attendanceTable = section.AddTable();
                        //    attendanceTable.Borders.Visible = false;
                        //    attendanceTable.AddColumn("10cm"); // chart
                        //    attendanceTable.AddColumn("1cm"); // spacer
                        //    attendanceTable.AddColumn("6cm"); // text for chart
                        //    var row = attendanceTable.AddRow();
                        //    row.Cells[0].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;

                        //    PngExporter.Export(plot, tempImagePath, 525, 400);
                        //    var image = row.Cells[0].AddImage(tempImagePath);
                        //    image.Width = "10cm";
                        //    image.LockAspectRatio = true;

                        //    var totalAbsentDays = student.TotalAbsences;

                        //    var attendanceText = row.Cells[2];
                        //    var p = attendanceText.AddParagraph();
                        //    p.AddLineBreak();
                        //    p.AddLineBreak();
                        //    var chartTitle = p.AddFormattedText("Total Days Absent", TextFormat.Bold);
                        //    chartTitle.Font.Size = 12;
                        //    p.AddLineBreak();
                        //    p.AddLineBreak();
                        //    p.AddText("Below is the total number of days you were marked absent for all of last school year. This number includes excused and unexcused absences, but does not include school related absences. ");

                        //    p.AddLineBreak();
                        //    p.AddLineBreak();

                        //    var absentDays = p.AddFormattedText($"{totalAbsentDays}", TextFormat.Bold);
                        //    absentDays.Font.Size = 20;












                            //                            // KEEP THIS CODE!!!! This is what should appear next to the attendance graph. Only removed to show the total number of absences (2/16/2026)

                            //                            //var attendanceText = row.Cells[2];
                            //                            //var p = attendanceText.AddParagraph();
                            //                            //p.AddLineBreak();
                            //                            //p.AddLineBreak();
                            //                            //var chartTitle = p.AddFormattedText("Attendance Graph", TextFormat.Bold);
                            //                            //chartTitle.Font.Size = 12;
                            //                            //p.AddLineBreak();
                            //                            //p.AddLineBreak();
                            //                            //p.AddText("The points on the chart represent the number of periods missed for that week.");
                            //                            //p.AddLineBreak();
                            //                            //p.AddLineBreak();
                            //                            //p.AddText("The red line at the bottom of the chart represents 10% of missed clases. If the datapoint for a week is above that line, then you have missed more than 10% of your classes for the week.");
                            //                            //p.AddLineBreak();
                            //                            //p.AddLineBreak();
                            //                            //p.AddText("To avoid being chronically absent, you need to miss less than 10% of your classes.");

                        //}
                        //catch (IOException ioEx)
                        //{
                        //    Console.WriteLine($"Could not create or use chart image for {student.StudentId}: {ioEx.Message}");
                        //    continue;
                        //}
                        //catch (Exception ex)
                        //{
                        //    Console.WriteLine($"Unexpected error during chart generation for {student.StudentId}: {ex.Message}");
                        //    continue;
                        //}

                        //section.AddParagraph();

                        //// ***GRADE TABLE***
                        //var studentGrades = grades.Where(g => g.StudentId == student.StudentId).ToList();
                        //var latestDate = studentGrades.Max(g => g.Date);
                        //var latestGrades = studentGrades.Where(g => g.Date.Date == latestDate).ToList();
                        //var studentSchedule = schedules.Where(s => s.StudentId == student.StudentId).OrderBy(s => s.Period).ToList();

                        //var gradeTable = section.AddTable();
                        //gradeTable.Borders.Width = 0.75;
                        //gradeTable.AddColumn("5cm"); // Course
                        //gradeTable.AddColumn("1.5cm"); // Grade
                        //gradeTable.AddColumn("1.5cm"); // %
                        //gradeTable.AddColumn("9cm"); // Missing Assignments
                        //gradeTable.Columns[1].Format.Alignment = ParagraphAlignment.Center;

                        ////var row = gradeTable.AddRow();

                        //var header = gradeTable.AddRow();
                        //header.Height = "0.5cm";
                        //header.Shading.Color = Colors.LightGray;
                        //header.Format.Font.Bold = true;
                        //header.Cells[0].AddParagraph("Class");
                        //header.Cells[1].AddParagraph("Grade");
                        //header.Cells[2].AddParagraph("%");
                        //header.Cells[3].AddParagraph("Missing Assignments");
                        //gradeTable.Rows[0].Format.Alignment = ParagraphAlignment.Center;

                        //for (int i = 0; i < header.Cells.Count; i++)
                        //{
                        //    header.Cells[i].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
                        //}

                        //foreach (var sched in studentSchedule)
                        //{
                        //    var grade = studentGrades.FirstOrDefault(g => g.Course == sched.Description)?.Grade ?? "N/A";
                        //    var r = gradeTable.AddRow();
                        //    r.Height = "1cm";
                        //    r.Cells[0].AddParagraph(sched.Description);
                        //    r.Cells[1].AddParagraph(grade);
                        //    r.Cells[2].AddParagraph(""); // for %
                        //    r.Cells[3].AddParagraph(""); // for missing assignements

                        //    for (int i = 0; i < r.Cells.Count; i++)
                        //    {
                        //        r.Cells[i].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
                        //    }
                        //}

                        //                        // Attendance Goals Formatting
                        //                        var anchorFrame = section.AddTextFrame();
                        //                        anchorFrame.Width = "17cm";
                        //                        anchorFrame.Height = "6cm";
                        //                        anchorFrame.Top = "15cm"; // distance from the top of the page for the top of the TextFrame
                        //                        anchorFrame.RelativeVertical = RelativeVertical.Page;

                        //                        // Attendance Goals Text
                        //var notesHeader = anchorFrame.AddParagraph("MY ATTENDANCE SUCCESS PLAN");
                        //notesHeader.Format.Alignment = ParagraphAlignment.Center;
                        //notesHeader.Format.Font.Size = 14;
                        //notesHeader.Format.Font.Bold = true;

                        //var subHeader = section.AddParagraph("POSSIBLE STRATEGIES TO REACH MY ATTENDANCE GOALS");
                        //subHeader.Format.Font.Size = 11;
                        //subHeader.Format.Font.Bold = true;
                        //subHeader.Format.SpaceAfter = "0.2cm";

                        //                        string[] strategies =
                        //                        {
                        //                            "I will make attending school and every class on time every day a priority.",
                        //                            "I will keep track of my attendance and absences and can use the attached calendar.",
                        //                            "I will maintain a bedtime routine and set my alarm for ______ a.m.",
                        //                            "I will find a relative, friend or neighbor who can take me to school if I miss my bus.",
                        //                            "When I am struggling with a challenge that is keeping me from school, I will confide in an adult at school and seek help. I can list adults and friends on the Help Bank (attached).",
                        //                            "I will try to set up medical and dental appointments for weekdays after school.",
                        //                            "I will attend school every day unless I’m sick with a contagious illness, including Covid-19.",
                        //                            "If I cannot avoid missing school, I will contact my teachers to ask for materials and find out what I missed."
                        //                        };

                        //                        foreach (var strategy in strategies)
                        //                        {
                        //                            var p = section.AddParagraph();
                        //                            p.Format.LeftIndent = "0.5cm";
                        //                            p.Format.FirstLineIndent = "-0.3cm";
                        //                            p.Format.SpaceAfter = "0.1cm";
                        //                            p.AddText("- " + strategy);
                        //                        }

                        //                        section.AddParagraph();

                        //                        var commitHeader = section.AddParagraph("To maintain positive attendance, I commit to the following:");
                        //                        commitHeader.Format.Font.Size = 11;
                        //                        commitHeader.Format.SpaceAfter = "0.2cm";

                        //                        // Commitment table
                        //                        var commitTable = section.AddTable();
                        //                        commitTable.Borders.Width = 0.75;
                        //                        commitTable.AddColumn("1cm");
                        //                        commitTable.AddColumn("16cm");

                        //                        for (int i = 1; i <= 3; i++)
                        //                        {
                        //                            var row = commitTable.AddRow();
                        //                            row.Height = "1cm";
                        //                            row.Cells[0].AddParagraph($"{i}.");
                        //                            row.Cells[1].AddParagraph(" ");
                        //                            row.Cells[0].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
                        //                            row.Cells[1].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
                        //                        }

                        //                        section.AddParagraph();

                        //                        var reviewNote = section.AddParagraph("*We will review progress to meet this goal in one month.*");
                        //                        reviewNote.Format.SpaceAfter = "0.5cm";

                        //                        // Signature lines
                        //                        var studentSig = section.AddParagraph();
                        //                        studentSig.AddText("Student Signature: ________________________________    Date: __________");
                        //                        studentSig.Format.SpaceAfter = "0.4cm";

                        //                        var staffSig = section.AddParagraph();
                        //                        staffSig.AddText("School Staff Signature: ___________________________    Date: __________");
                        //                        staffSig.Format.SpaceAfter = "0.3cm";

                        //                        //var noteBox = anchorFrame.AddTable();
                        //                        //noteBox.Borders.Width = 1;
                        //                        //noteBox.AddColumn("17cm");
                        //                        //var noteRow = noteBox.AddRow();
                        //                        //noteRow.Height = "3cm";

                        //// Signature line
                        //var signature = anchorFrame.AddParagraph("Teacher Signature: __________________________________________");
                        //signature.Format.SpaceBefore = "1cm";
                        //signature.Format.Font.Size = 14;
            //        }
            //        catch (Exception studentEx)
            //        {
            //            Console.WriteLine($"Error generating report section for student {student.StudentId}: {studentEx.Message}");

            //        }
            //    }

            //}

            //            //foreach (var student in students)
            //            //{
            //            //    try
            //            //    {

            //            //        var section = document.AddSection();

            //            //        // Header: Student name (left) and logo (right)
            //            //        var headerTable = section.AddTable();
            //            //        headerTable.Borders.Visible = false;
            //            //        headerTable.AddColumn("15cm"); // Name column
            //            //        headerTable.AddColumn("2cm");  // Logo column

            //            //        var headerRow = headerTable.AddRow();                    

            //            //        // Left Cell: Student name
            //            //        var nameCell = headerRow.Cells[0];
            //            //        var namePara = nameCell.AddParagraph($"{student.FirstName} {student.LastName}");
            //            //        namePara.Format.Font.Size = 22;
            //            //        namePara.Format.Font.Bold = true;

            //            //        // Right Cell: Logo
            //            //        var logoCell = headerRow.Cells[1];
            //            //        string logoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "LR Logo.jpg");


            //            //        if (File.Exists(logoPath))
            //            //        {
            //            //            var logo = logoCell.AddImage(logoPath);
            //            //            logo.Width = "2cm";
            //            //            logo.Height = "2cm";
            //            //            logo.LockAspectRatio = true;
            //            //            logoCell.Format.Alignment = ParagraphAlignment.Right;
            //            //        }
            //            //        else
            //            //        {
            //            //            logoCell.AddParagraph(""); // Empty space if logo missing
            //            //        }

            //            //        // ***ATTENDANCE CHART***
            //            //        var studentAttendance = attendance
            //            //            .Where(a => a.StudentId == student.StudentId && (a.Type == "Excused" || a.Type == "Unexcused")).ToList();

            //            //        //var minDate = studentAttendance.Any() ? studentAttendance.Min(a => a.Date) : DateTime.Now.AddMonths(-1); // needs to be changed to start of the school year
            //            //        var minDate = new DateTime(2025, 9, 2);
            //            //        //var maxDate = DateTime.Now; // needs to be changed to the most recent date in the database, not the current date
            //            //        var maxDate = new DateTime(2025, 9, 30);
            //            //        int startOffset = (int)DayOfWeek.Friday - (int)minDate.DayOfWeek;
            //            //        if (startOffset < 0) startOffset += 7;
            //            //        var firstFriday = minDate.AddDays(startOffset).Date;

            //            //        var allFridays = new List<DateTime>();
            //            //        for (var d = firstFriday; d <= maxDate; d = d.AddDays(7))
            //            //            allFridays.Add(d);

            //            //        var rawGrouped = studentAttendance
            //            //            .GroupBy(a => a.Date.AddDays((int)DayOfWeek.Friday - (int)a.Date.DayOfWeek).Date)
            //            //            .ToDictionary(g => g.Key, g => g.Count());

            //            //        var absencesByWeek = allFridays.ToDictionary(f => f, f => rawGrouped.ContainsKey(f) ? rawGrouped[f] : 0);

            //            //        var plot = new PlotModel
            //            //        {
            //            //            Padding = new OxyThickness(0, 0, 0, 0),
            //            //        };
            //            //        plot.Title = null;
            //            //        plot.TitlePadding = 0;
            //            //        plot.Axes.Add(new LinearAxis
            //            //        {
            //            //            Position = AxisPosition.Left,
            //            //            Minimum = 0,
            //            //            Maximum = 35,
            //            //            MajorStep = 5,
            //            //            Title = "Number of Missed Classes per Week",
            //            //            MajorGridlineStyle = OxyPlot.LineStyle.Solid, // added OxyPlot.
            //            //            MajorGridlineColor = OxyColors.Gray,
            //            //            MajorGridlineThickness = 0.5
            //            //        });
            //            //        var categoryAxis = new CategoryAxis
            //            //        {
            //            //            Position = AxisPosition.Bottom,
            //            //            Title = "Week Ending (Friday)",
            //            //            Angle = -90
            //            //        };
            //            //        foreach (var date in absencesByWeek.Keys)
            //            //        {
            //            //            categoryAxis.Labels.Add(date.ToString("M/d/yyyy"));
            //            //        }
            //            //        plot.Axes.Add(categoryAxis);

            //            //        // Formatting the chart line
            //            //        var series = new LineSeries
            //            //        {
            //            //            Color = OxyColor.Parse("#4285f4"),
            //            //            MarkerType = MarkerType.Circle,
            //            //            MarkerSize = 4,
            //            //            MarkerStroke = OxyColor.Parse("#4285f4"),
            //            //            MarkerFill = OxyColor.Parse("#4285f4")
            //            //        };

            //            //        int index = 0;
            //            //        foreach (var kvp in absencesByWeek)
            //            //        {
            //            //            series.Points.Add(new DataPoint(index++, kvp.Value));
            //            //        }
            //            //        plot.Series.Add(series);


            //            //        var chronicAbsenceLine = new LineAnnotation
            //            //        {
            //            //            Type = LineAnnotationType.Horizontal,
            //            //            Y = 3.5,
            //            //            Color = OxyColors.Red,
            //            //            LineStyle = OxyPlot.LineStyle.Dash // added OxyPlot.
            //            //        };
            //            //        plot.Annotations.Add(chronicAbsenceLine);

            //            //        var tempImagePath = Path.Combine(Path.GetTempPath(), $"chart_{student.StudentId}_{DateTime.Now.Ticks}.png");
            //            //        tempImagePaths.Add(tempImagePath);

            //            //        try
            //            //        {
            //            //            var attendanceTable = section.AddTable();
            //            //            attendanceTable.Borders.Visible = false;
            //            //            attendanceTable.AddColumn("10cm"); // chart
            //            //            attendanceTable.AddColumn("1cm"); // spacer
            //            //            attendanceTable.AddColumn("6cm"); // text for chart
            //            //            var row = attendanceTable.AddRow();
            //            //            row.Cells[0].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;

            //            //            PngExporter.Export(plot, tempImagePath, 525, 400);
            //            //            var image = row.Cells[0].AddImage(tempImagePath);
            //            //            image.Width = "10cm";
            //            //            image.LockAspectRatio = true;

            //            //            var attendanceText = row.Cells[2];
            //            //            var p = attendanceText.AddParagraph();
            //            //            p.AddLineBreak();
            //            //            p.AddLineBreak();
            //            //            var chartTitle = p.AddFormattedText("Attendance Graph", TextFormat.Bold);
            //            //            chartTitle.Font.Size = 12;
            //            //            p.AddLineBreak();
            //            //            p.AddLineBreak();
            //            //            p.AddText("The points on the chart represent the number of periods missed for that week.");
            //            //            p.AddLineBreak();
            //            //            p.AddLineBreak();
            //            //            p.AddText("The red line at the bottom of the chart represents 10% of missed clases. If the datapoint for a week is above that line, then you have missed more than 10% of your classes for the week.");
            //            //            p.AddLineBreak();
            //            //            p.AddLineBreak();
            //            //            p.AddText("To avoid being chronically absent, you need to miss less than 10% of your classes.");

            //            //        }
            //            //        catch (IOException ioEx)
            //            //        {
            //            //            Console.WriteLine($"Could not create or use chart image for {student.StudentId}: {ioEx.Message}");
            //            //            continue;
            //            //        }
            //            //        catch (Exception ex)
            //            //        {
            //            //            Console.WriteLine($"Unexpected error during chart generation for {student.StudentId}: {ex.Message}");
            //            //            continue;
            //            //        }

            //            //        section.AddParagraph();

            //            //        // ***GRADE TABLE***
            //            //        var studentGrades = grades.Where(g => g.StudentId == student.StudentId).ToList();
            //            //        var studentSchedule = schedules.Where(s => s.StudentId == student.StudentId).OrderBy(s => s.Period).ToList();

            //            //        var gradeTable = section.AddTable();
            //            //        gradeTable.Borders.Width = 0.75;
            //            //        gradeTable.AddColumn("5cm"); // Course
            //            //        gradeTable.AddColumn("1.5cm"); // Grade
            //            //        gradeTable.AddColumn("1.5cm"); // %
            //            //        gradeTable.AddColumn("9cm"); // Missing Assignments
            //            //        gradeTable.Columns[1].Format.Alignment = ParagraphAlignment.Center;

            //            //        //var row = gradeTable.AddRow();

            //            //        var header = gradeTable.AddRow();
            //            //        header.Height = "0.5cm";
            //            //        header.Shading.Color = Colors.LightGray;
            //            //        header.Format.Font.Bold = true;
            //            //        header.Cells[0].AddParagraph("Class");
            //            //        header.Cells[1].AddParagraph("Grade");
            //            //        header.Cells[2].AddParagraph("%");
            //            //        header.Cells[3].AddParagraph("Missing Assignments");
            //            //        gradeTable.Rows[0].Format.Alignment = ParagraphAlignment.Center;

            //            //        for (int i = 0; i < header.Cells.Count; i++)
            //            //        {
            //            //            header.Cells[i].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
            //            //        }

            //            //        foreach (var sched in studentSchedule)
            //            //        {
            //            //            var grade = studentGrades.FirstOrDefault(g => g.Course == sched.Description)?.Grade ?? "N/A";
            //            //            var r = gradeTable.AddRow();
            //            //            r.Height = "1cm";
            //            //            r.Cells[0].AddParagraph(sched.Description);
            //            //            r.Cells[1].AddParagraph(grade);
            //            //            r.Cells[2].AddParagraph(""); // for %
            //            //            r.Cells[3].AddParagraph(""); // for missing assignements

            //            //            for (int i = 0; i < r.Cells.Count; i++)
            //            //            {
            //            //                r.Cells[i].VerticalAlignment = MigraDoc.DocumentObjectModel.Tables.VerticalAlignment.Center;
            //            //            }
            //            //        }

            //            //        // NOTES & SIGNATURE FRAME
            //            //        var anchorFrame = section.AddTextFrame();
            //            //        anchorFrame.Width = "17cm";
            //            //        anchorFrame.Height = "6cm";
            //            //        anchorFrame.Top = "22cm"; // distance from the top of the page for the top of the TextFrame
            //            //        anchorFrame.RelativeVertical = RelativeVertical.Page;

            //            //        // Action Items box
            //            //        var notesHeader = anchorFrame.AddParagraph("Action Items & Notes");
            //            //        notesHeader.Format.Alignment = ParagraphAlignment.Center;
            //            //        notesHeader.Format.Font.Size = 14;
            //            //        notesHeader.Format.Font.Bold = true;

            //            //        var noteBox = anchorFrame.AddTable();
            //            //        noteBox.Borders.Width = 1;
            //            //        noteBox.AddColumn("17cm");
            //            //        var noteRow = noteBox.AddRow();
            //            //        noteRow.Height = "3cm";

            //            //        // Signature line
            //            //        var signature = anchorFrame.AddParagraph("Teacher Signature: __________________________________________");
            //            //        signature.Format.SpaceBefore = "1cm";
            //            //        signature.Format.Font.Size = 14;
            //            //    }
            //            //    catch (Exception studentEx) 
            //            //    {
            //            //        Console.WriteLine($"Error generating report section for student {student.StudentId}: {studentEx.Message}");

            //            //    }
            //            //}

            //var renderer = new PdfDocumentRenderer(true)
            //            {
            //                Document = document
            //            };
            //            try
            //            {
            //                renderer.RenderDocument();

            //                var outputPath = Path.Combine(outputFolder, $"StudentReports_Formatted_{DateTime.Now:yyyyMMdd}.pdf");

            //                renderer.PdfDocument.Save(outputPath);
            //                Console.WriteLine($"Formatted report saved to: {outputPath}");

            //                foreach (var path in tempImagePaths)
            //                {
            //                    try
            //                    {
            //                        if (File.Exists(path)) File.Delete(path);
            //                    }
            //                    catch (Exception deleteEx)
            //                    {

            //                        Console.WriteLine($"Warning: couldn't delete temp image {path}: {deleteEx.Message}");
            //                    }
            //                }
            //            }
            //            catch (IOException ioEx)
            //            {
            //                Console.WriteLine($"IO error saving PDF: {ioEx.Message}");
            //            }
            //            catch (Exception ex)
            //            {
            //                Console.WriteLine($"Unexpected error saving PDF: {ex.Message}");
            //            }
            //        }

//        private static void AddAdvisorCoverPage(Document doc, string advisorName)
//        {
//            var section = doc.AddSection();
//            // Make it a single, clean title page
//            //section.PageSetup.TopMargin = Unit.FromInch(2);
//            //section.PageSetup.BottomMargin = Unit.FromInch(2);
//            //section.PageSetup.LeftMargin = Unit.FromInch(1);
//            //section.PageSetup.RightMargin = Unit.FromInch(1);

//            var title = section.AddParagraph(string.IsNullOrWhiteSpace(advisorName) ? "Advisor (Unassigned)" : advisorName);
//            title.Format.Font.Size = 28;
//            title.Format.Font.Bold = true;
//            title.Format.Alignment = ParagraphAlignment.Center;
//            title.Format.SpaceBefore = "3in";

//            //var p = section.AddParagraph(
//            //    advisorId.HasValue ? $"Advisor {advisorId.Value}" : "Advisor (Unassigned)");
//            //p.Format.Font.Size = 28;
//            //p.Format.Font.Bold = true;
//            //p.Format.Alignment = ParagraphAlignment.Center;
//            //p.Format.SpaceBefore = "3in";   // push to vertical center-ish
//            //p.Format.SpaceAfter = "0.3in";
//        }

//        private static void AddNoAttendanceSection(Document document, Student student)
//        {
//            var section = document.AddSection();

//            var header = section.AddParagraph();
//            header.AddFormattedText($"{student.FirstName} {student.LastName}", TextFormat.Bold);
//            header.Format.SpaceAfter = "0.2in";

//            var message = section.AddParagraph();
//            message.AddText("No attendance data available for this student during the selected period.");
//            message.Format.SpaceAfter = "0.5in";
//        }

//    }


//}
