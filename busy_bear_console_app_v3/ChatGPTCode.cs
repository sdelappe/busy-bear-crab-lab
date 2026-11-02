// Required Namespaces
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using OxyPlot;
using OxyPlot.Series;
//using OxyPlot.ImageSharp;
using System.Xml.Linq;

// C# Data Models for Attendance, Grades, Schedule, and Student Info

internal class Student
{
    public int StudentId { get; set; } // Primary Key
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public int GradeLevel { get; set; }
}

internal class AttendanceRecord
{
    public int AttendanceId { get; set; } // Primary Key
    public int StudentId { get; set; } // Foreign Key
    public DateTime Date { get; set; }
    public string Day { get; set; }
    public string Period { get; set; }
    public string Code { get; set; }
    public string Type { get; set; } // Tardy, Excused, Unexcused
}

internal class GradeRecord
{
    public int GradeId { get; set; } // Primary Key
    public int StudentId { get; set; } // Foreign Key
    public string Course { get; set; }
    public string Grade { get; set; }
    public DateTime Date { get; set; }
}

internal class ScheduleRecord
{
    public int ScheduleId { get; set; } // Primary Key
    public int StudentId { get; set; } // Foreign Key
    public string Period { get; set; }
    public string Description { get; set; }
    public string Term { get; set; }
}

public static class PdfReportGenerator
{
//    public static void GenerateStudentReports(string connectionString)
//    {
//        var students = LoadStudents(connectionString);
//        var doc = new Document();

//        foreach (var student in students)
//        {
//            var grades = LoadGrades(connectionString, student.StudentId);
//            var schedule = LoadSchedule(connectionString, student.StudentId);
//            var attendance = LoadAttendance(connectionString, student.StudentId);

//            var section = doc.AddSection();
//            section.AddParagraph($"{student.FirstName} {student.LastName}", "Heading1");

//            var table = section.AddTable();
//            table.Borders.Width = 0.75;
//            table.AddColumn("2cm");
//            table.AddColumn("8cm");
//            table.AddColumn("2cm");

//            var headerRow = table.AddRow();
//            headerRow.Cells[0].AddParagraph("Period");
//            headerRow.Cells[1].AddParagraph("Course");
//            headerRow.Cells[2].AddParagraph("Grade");

//            foreach (var sched in schedule.OrderBy(s => s.Period))
//            {
//                var grade = grades.FirstOrDefault(g => g.Course == sched.Description);
//                var row = table.AddRow();
//                row.Cells[0].AddParagraph(sched.Period);
//                row.Cells[1].AddParagraph(sched.Description);
//                row.Cells[2].AddParagraph(grade?.Grade ?? "");
//            }

//            section.Add(table);

//            string chartPath = GenerateAbsenceChart(student.StudentId, attendance);
//            var image = section.AddImage(chartPath);
//            image.Width = "14cm";
//        }

//        var renderer = new PdfDocumentRenderer(true);
//        renderer.Document = doc;
//        renderer.RenderDocument();
//        renderer.PdfDocument.Save("AllStudentReports.pdf");
//    }

//    private static List<Student> LoadStudents(string connStr)
//    {
//        var list = new List<Student>();
//        using var conn = new SqlConnection(connStr);
//        conn.Open();
//        using var cmd = new SqlCommand("SELECT StudentId, FirstName, LastName, GradeLevel FROM Students", conn);
//        using var reader = cmd.ExecuteReader();
//        while (reader.Read())
//        {
//            list.Add(new Student
//            {
//                StudentId = reader.GetInt32(0),
//                FirstName = reader.GetString(1),
//                LastName = reader.GetString(2),
//                GradeLevel = reader.GetInt32(3)
//            });
//        }
//        return list;
//    }

//    private static List<GradeRecord> LoadGrades(string connStr, int studentId)
//    {
//        var list = new List<GradeRecord>();
//        using var conn = new SqlConnection(connStr);
//        conn.Open();
//        using var cmd = new SqlCommand("SELECT Course, Grade, Date FROM Grades WHERE StudentId = @id", conn);
//        cmd.Parameters.AddWithValue("@id", studentId);
//        using var reader = cmd.ExecuteReader();
//        while (reader.Read())
//        {
//            list.Add(new GradeRecord
//            {
//                StudentId = studentId,
//                Course = reader.GetString(0),
//                Grade = reader.GetString(1),
//                Date = reader.GetDateTime(2)
//            });
//        }
//        return list;
//    }

//    private static List<ScheduleRecord> LoadSchedule(string connStr, int studentId)
//    {
//        var list = new List<ScheduleRecord>();
//        using var conn = new SqlConnection(connStr);
//        conn.Open();
//        using var cmd = new SqlCommand("SELECT Period, Description, Term FROM Schedule WHERE StudentId = @id", conn);
//        cmd.Parameters.AddWithValue("@id", studentId);
//        using var reader = cmd.ExecuteReader();
//        while (reader.Read())
//        {
//            list.Add(new ScheduleRecord
//            {
//                StudentId = studentId,
//                Period = reader.GetString(0),
//                Description = reader.GetString(1),
//                Term = reader.GetString(2)
//            });
//        }
//        return list;
//    }

//    private static List<AttendanceRecord> LoadAttendance(string connStr, int studentId)
//    {
//        var list = new List<AttendanceRecord>();
//        using var conn = new SqlConnection(connStr);
//        conn.Open();
//        using var cmd = new SqlCommand("SELECT Date, Day, Period, Code, Type FROM Attendance WHERE StudentId = @id", conn);
//        cmd.Parameters.AddWithValue("@id", studentId);
//        using var reader = cmd.ExecuteReader();
//        while (reader.Read())
//        {
//            list.Add(new AttendanceRecord
//            {
//                StudentId = studentId,
//                Date = reader.GetDateTime(0),
//                Day = reader.GetString(1),
//                Period = reader.GetString(2),
//                Code = reader.GetString(3),
//                Type = reader.GetString(4)
//            });
//        }
//        return list;
//    }

//    private static string GenerateAbsenceChart(int studentId, List<AttendanceRecord> records)
//    {
//        var schoolYearStart = new DateTime(DateTime.Now.Month >= 8 ? DateTime.Now.Year : DateTime.Now.Year - 1, 8, 1);

//        var data = records
//            .Where(r => (r.Type == "Excused" || r.Type == "Unexcused") && r.Date >= schoolYearStart)
//            .GroupBy(r => System.Globalization.CultureInfo.CurrentCulture.Calendar.GetWeekOfYear(
//                r.Date, System.Globalization.CalendarWeekRule.FirstDay, DayOfWeek.Monday))
//            .Select(g => new { Week = g.Key, Count = g.Count() })
//            .OrderBy(x => x.Week)
//            .ToList();

//        var model = new PlotModel { Title = "Absences by Week (School Year to Date)" };
//        var line = new LineSeries();
//        foreach (var point in data)
//            line.Points.Add(new DataPoint(point.Week, point.Count));

//        model.Series.Add(line);

//        string path = $"Chart_{studentId}.png";
//        using var stream = File.Create(path);
//        var exporter = new PngExporter { Width = 600, Height = 300 };
//        exporter.Export(model, stream);

//        return path;
//    }
//}

//public class Program
//{
//    public static void Main(string[] args)
//    {
//        try
//        {
//            string connectionString = "YourConnectionStringHere";
//            PdfReportGenerator.GenerateStudentReports(connectionString);
//            Console.WriteLine("Combined PDF report generated successfully.");
//        }
//        catch (Exception ex)
//        {
//            Console.WriteLine($"Fatal error: {ex.Message}");
//        }
//    }
}
