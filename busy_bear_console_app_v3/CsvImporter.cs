using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
//using Microsoft.VisualBasic.FileIO;
using System.Globalization;
using OxyPlot.Series;
using System.Data.SqlClient;

namespace busy_bear_console_app_v3
{
    internal class CsvImporter
    {
        public static Dictionary<int, AdvisorInfo> LoadAdvisorMap(string filePath)
        {
            
            var advisorMap = new Dictionary<int, AdvisorInfo>();

            try
            {
                var lines = File.ReadAllLines(filePath).Skip(1);
                int lineNumber = 2;

                foreach (var line in lines)
                {
                    try
                    {
                        var fields = line.Split(',');
                        int studentId = int.Parse(fields[3]);
                        var advisorId = int.Parse(fields[4]);
                        var advisorName = fields[5];

                        advisorMap[studentId] = new AdvisorInfo(advisorId, advisorName); // last one wins if duplicates

                    }
                    catch (Exception)
                    {

                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing advisor CSV: {ex.Message}");
            }
            return advisorMap;
        }

        public static List<Student> ParseStudents(string filePath)
        {
            try
            {
                var lines = File.ReadAllLines(filePath).Skip(1);
                var students = new List<Student>();
                var seen = new HashSet<int>();

                foreach (var line in lines)
                {
                    var cols = line.Split(',');
                    var id = int.Parse(cols[3]);
                    if (!seen.Contains(id))
                    {
                        seen.Add(id);
                        students.Add(new Student
                        {
                            FirstName = cols[0],
                            LastName = cols[1],
                            GradeLevel = int.Parse(cols[2]),
                            StudentId = id
                        });
                    }
                }
                return students;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing students: {ex.Message}");
                return new List<Student>();
            }
        }

        public static List<AttendanceRecord> ParseAttendanceCsv(string filePath)
        {
            var records = new List<AttendanceRecord>();
            try
            {
                var lines = File.ReadAllLines(filePath).Skip(1);
                int lineNumber = 2; // skips the header

                foreach (var line in lines)
                {
                    try
                    {
                        var cols = line.Split(',');

                        // Skip if studentId or date are missing
                        if (string.IsNullOrWhiteSpace(cols[3]) || string.IsNullOrWhiteSpace(cols[5]))
                        {
                            var name = $"{cols[0]} {cols[1]}";
                            Console.WriteLine($"Skipping {name} on line {lineNumber} due to missing StudentId or Date.");
                            lineNumber++;
                            continue;
                        }

                        int studentId = int.Parse(cols[3]);
                        var date = DateTime.ParseExact(
                            cols[5].Trim(),
                            new[] { "M/d/yyyy", "MM/dd/yyyy" },  
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None
                            );
                        var day = cols[6];

                        for (int i = 7; i <= 13; i++) // Periods -01- to -07-
                        {
                            var period = $"-{(i - 6).ToString("D2")}-";
                            var code = cols[i].Trim();
                            if (string.IsNullOrWhiteSpace(code)) continue;

                            string type = null;
                            code = code.Trim();
                            if (Regex.IsMatch(code, @"^(K|L|T|R)|K$")) type = "Tardy";
                            else if (Regex.IsMatch(code, @"^(1|3|E|Q|O|D|S|X)|K$|L$")) type = "Excused";
                            else if (Regex.IsMatch(code, @"^(2|U|W|N)|K$|L$")) type = "Unexcused";

                            if (type != null)
                            {
                                records.Add(new AttendanceRecord
                                {
                                    StudentId = studentId,
                                    Date = date,
                                    Day = day,
                                    Period = period,
                                    Code = code,
                                    Type = type
                                });
                            }
                        }
                    } 
                    catch (Exception lineEx)
                    {
                        Console.WriteLine($"Error parsing line {lineNumber}: {line}");
                        Console.WriteLine($"    Reason: {lineEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing attendance CSV: {ex.Message}");
            }
            return records;
        }

        public static List<GradeRecord> ParseGradeCsv(string filePath)
        {
            var records = new List<GradeRecord>();
            try
            {
                var lines = File.ReadAllLines(filePath).Skip(1);
                int lineNumber = 2;

                foreach (var line in lines)
                {
                    try
                    {
                        var fields = line.Split(',');
                        int studentId = int.Parse(fields[3]);
                        var course = fields[4];
                        var grade = fields[5];
                        var date = DateTime.ParseExact(
                            fields[6].Trim(),
                            new[] { "M/d/yyyy", "MM/dd/yyyy" },
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None
                        );

                        records.Add(new GradeRecord
                        {
                            StudentId = studentId,
                            Course = course,
                            Grade = grade,
                            Date = date
                        });
                    }
                    catch (Exception lineEx) 
                    {
                        Console.WriteLine($"Error parsing grades line {lineNumber}: {line}");
                        Console.WriteLine($"    Reason: {lineEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing grade CSV: {ex.Message}");
            }
            return records;
        }

        public static List<ScheduleRecord> ParseScheduleCsv(string filePath)
        {
            var records = new List<ScheduleRecord>();
            try
            {
                var lines = File.ReadAllLines(filePath).Skip(1);
                int lineNumber = 2;

                foreach (var line in lines)
                {
                    try
                    {
                        var fields = line.Split(',');
                        int studentId = int.Parse(fields[3]);
                        var period = fields[4];
                        var description = fields[5];
                        var term = fields[7];

                        records.Add(new ScheduleRecord
                        {
                            StudentId = studentId,
                            Period = period,
                            Description = description,
                            Term = term
                        });
                    }
                    catch (Exception lineEx) 
                    {
                        Console.WriteLine($"Error parsing schedule line {lineNumber}: {line}");
                        Console.WriteLine($"    Reason: {lineEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing schedule CSV: {ex.Message}");
            }
            return records;
        }


        // This is a silly method that is used to update the students' total absences based on the csv file that does not contain their student ID
        // It should be refactored to elsewhere in this project

        public static List<StudentTotalAbsences> ParseTotalAbsences(string filePath)
        {
            var rows = new List<StudentTotalAbsences>();
            var lines = File.ReadAllLines(filePath);

            foreach (var line in lines.Skip(1))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;

                int firstQuote = line.IndexOf('"');
                int secondQuote = line.IndexOf('"', firstQuote + 1);

                if (firstQuote < 0 || secondQuote <= firstQuote)
                    continue;

                // Extract full name inside quotes
                string fullName = line.Substring(firstQuote + 1, secondQuote - firstQuote - 1).Trim();

                // Extract number after the quoted section
                string absencePart = line.Substring(secondQuote + 1).Trim();
                if (absencePart.StartsWith(","))
                    absencePart = absencePart.Substring(1).Trim();

                if (!decimal.TryParse(absencePart, out decimal totalAbsences))
                    continue;

                var nameParts = fullName.Split(',');
                if (nameParts.Length != 2)
                    continue;

                rows.Add(new StudentTotalAbsences
                {
                    LastName = nameParts[0].Trim(),
                    FirstName = nameParts[1].Trim(),
                    TotalAbsences = totalAbsences
                });
            }

            return rows;
        }

        
    }
}
