using MigraDoc.DocumentObjectModel.Shapes;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using OxyPlot.Axes;
using OxyPlot.ImageSharp;
using OxyPlot.Series;
using OxyPlot;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class Holding
    {
        public static void GenerateReports(
        List<Student> students,
        List<GradeRecord> grades,
        List<AttendanceRecord> attendance,
        List<ScheduleRecord> schedules,
        string outputFolder)
        {
            var document = new Document();

            foreach (var student in students)
            {
                try
                {
                    var section = document.AddSection();

                    section.AddParagraph($"{student.FirstName} {student.LastName} (Grade {student.GradeLevel})")
                        .Format.Alignment = ParagraphAlignment.Left;

                    section.AddParagraph();

                    var studentGrades = grades.Where(g => g.StudentId == student.StudentId).ToList();
                    var studentSchedule = schedules.Where(s => s.StudentId == student.StudentId).OrderBy(s => s.Period).ToList();
                    var studentAttendance = attendance
                        .Where(a => a.StudentId == student.StudentId && (a.Type == "Excused" || a.Type == "Unexcused"))
                        .ToList();

                    // Attendance Graph First
                    if (studentAttendance.Any())
                    {
                        var minDate = studentAttendance.Min(a => a.Date);
                        var maxDate = studentAttendance.Max(a => a.Date);

                        int startOffset = (int)DayOfWeek.Friday - (int)minDate.DayOfWeek;
                        if (startOffset < 0) startOffset += 7;
                        var firstFriday = minDate.AddDays(startOffset).Date;

                        var allFridays = new List<DateTime>();
                        for (var d = firstFriday; d <= maxDate; d = d.AddDays(7))
                            allFridays.Add(d);

                        var rawGrouped = studentAttendance
                            .GroupBy(a => a.Date.AddDays((int)DayOfWeek.Friday - (int)a.Date.DayOfWeek).Date)
                            .ToDictionary(g => g.Key, g => g.Count());

                        var absencesByWeek = allFridays.ToDictionary(f => f, f => rawGrouped.ContainsKey(f) ? rawGrouped[f] : 0);

                        var plot = new PlotModel { Title = "Weekly Absences" };
                        plot.Axes.Add(new LinearAxis
                        {
                            Position = AxisPosition.Left,
                            Minimum = 0,
                            Maximum = 35,
                            Title = "Absences"
                        });
                        var categoryAxis = new CategoryAxis
                        {
                            Position = AxisPosition.Bottom,
                            Title = "Week Ending (Friday)",
                            Angle = -90
                        };
                        foreach (var date in absencesByWeek.Keys)
                            categoryAxis.Labels.Add(date.ToString("M/d/yyyy"));
                        plot.Axes.Add(categoryAxis);

                        var series = new LineSeries();
                        int index = 0;
                        foreach (var kvp in absencesByWeek)
                            series.Points.Add(new DataPoint(index++, kvp.Value));
                        plot.Series.Add(series);

                        var tempImagePath = Path.Combine(Path.GetTempPath(), $"attendance_{student.StudentId}_{DateTime.Now.Ticks}.png");
                        try
                        {
                            using (var stream = new FileStream(tempImagePath, FileMode.Create, FileAccess.Write))
                            {
                                PngExporter.Export(plot, tempImagePath, 600, 300);
                            }
                            var image = section.AddImage(tempImagePath);
                            image.Width = "15cm";
                            image.LockAspectRatio = true;
                        }
                        catch (IOException ioEx)
                        {
                            Console.WriteLine($"Could not create or use chart image for {student.StudentId}: {ioEx.Message}");
                            continue;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Unexpected error during chart generation for {student.StudentId}: {ex.Message}");
                            continue;
                        }
                        finally
                        {
                            try
                            {
                                if (File.Exists(tempImagePath))
                                    File.Delete(tempImagePath);
                            }
                            catch (Exception deleteEx)
                            {
                                Console.WriteLine($"Warning: could not delete temp image {tempImagePath}: {deleteEx.Message}");
                            }
                        }
                    }

                    section.AddParagraph();
                    var gradeTable = section.AddTable();
                    gradeTable.Borders.Width = 0.75;
                    gradeTable.AddColumn("8cm"); // Course
                    gradeTable.AddColumn("2cm"); // Grade
                    gradeTable.AddColumn("2cm"); // %
                    gradeTable.AddColumn("4cm"); // Missing Assignments

                    var headerRow = gradeTable.AddRow();
                    headerRow.Shading.Color = Colors.LightGray;
                    headerRow.Cells[0].AddParagraph("Course");
                    headerRow.Cells[1].AddParagraph("Grade");
                    headerRow.Cells[2].AddParagraph("%");
                    headerRow.Cells[3].AddParagraph("Missing Assignments");

                    foreach (var sched in studentSchedule)
                    {
                        var grade = studentGrades.FirstOrDefault(g => g.Course == sched.Description)?.Grade ?? "N/A";
                        var row = gradeTable.AddRow();
                        row.Cells[0].AddParagraph(sched.Description);
                        row.Cells[1].AddParagraph(grade);
                        row.Cells[2].AddParagraph(""); // Blank %
                        row.Cells[3].AddParagraph(""); // Blank missing assignments
                    }

                    section.AddParagraph("\n");
                    var notesHeader = section.AddParagraph("Action Items and Notes");
                    notesHeader.Format.Font.Size = 14;
                    notesHeader.Format.Font.Bold = true;

                    var notesFrame = section.AddTextFrame();
                    notesFrame.Width = "18cm";
                    notesFrame.Height = "6cm";
                    notesFrame.Left = ShapePosition.Left;
                    notesFrame.Top = ShapePosition.Top;
                    notesFrame.RelativeVertical = RelativeVertical.Line;
                    notesFrame.RelativeHorizontal = RelativeHorizontal.Margin;
                    notesFrame.LineFormat.Width = 1;

                    section.AddParagraph("\n");
                    var signatureRow = section.AddParagraph("Teacher Signature: _____________________________");
                    signatureRow.Format.SpaceBefore = "1cm";
                }
                catch (Exception studentEx)
                {
                    Console.WriteLine($"Error generating report section for student {student.StudentId}: {studentEx.Message}");
                }
            }

            var pdfRenderer = new PdfDocumentRenderer(true) { Document = document };

            try
            {
                pdfRenderer.RenderDocument();
                var outputPath = Path.Combine(outputFolder, $"StudentReports_{DateTime.Now:yyyyMMdd}.pdf");
                pdfRenderer.Save(outputPath);
                Console.WriteLine($"PDF report saved to: {outputPath}");
            }
            catch (IOException ioEx)
            {
                Console.WriteLine($"IO error saving PDF: {ioEx.Message}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error saving PDF: {ex.Message}");
            }
        }
    }
}
