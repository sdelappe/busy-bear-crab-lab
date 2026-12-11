using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace busy_bear_console_app_v3
{
    // Parses the CSV exports. Every parser follows the same rules:
    //   - Line numbers match a spreadsheet: the header is line 1, the first data row is line 2.
    //   - Blank lines are skipped.
    //   - A bad line is logged to the ErrorLog with its line number, then skipped; parsing continues.
    //   - A file that can't be read is logged as an error and treated as empty.
    // Each parser has a file version (used by the app) and a FromLines version (used by the tests).
    internal class CsvImporter
    {
        // ---------- Shared helpers ----------

        private static string[] ReadAllLinesOrLog(string filePath, string fileLabel, ErrorLog errors)
        {
            try
            {
                return File.ReadAllLines(filePath);
            }
            catch (Exception ex)
            {
                errors.Add($"{fileLabel}: could not read file: {ex.Message}");
                return Array.Empty<string>();
            }
        }

        // Calls parseLine for every data line. If parseLine throws, the error is logged
        // with the line number and the next line is processed.
        private static void ForEachDataLine(
            IEnumerable<string> lines, string fileLabel, ErrorLog errors, Action<string> parseLine)
        {
            int lineNumber = 0;
            foreach (var line in lines)
            {
                lineNumber++;
                if (lineNumber == 1) continue;                  // header
                if (string.IsNullOrWhiteSpace(line)) continue;  // blank line

                try
                {
                    parseLine(line);
                }
                catch (Exception ex)
                {
                    errors.Add($"{fileLabel} line {lineNumber}: {ex.Message}");
                }
            }
        }

        private static string[] SplitColumns(string line, int minimumColumns)
        {
            var cols = line.Split(',');
            if (cols.Length < minimumColumns)
            {
                throw new FormatException(
                    $"expected at least {minimumColumns} columns but found {cols.Length}");
            }
            return cols;
        }

        // ---------- Advisors ----------

        public static Dictionary<int, AdvisorInfo> LoadAdvisorMap(string filePath, ErrorLog errors)
            => LoadAdvisorMapFromLines(ReadAllLinesOrLog(filePath, "Advisors", errors), errors);

        public static Dictionary<int, AdvisorInfo> LoadAdvisorMapFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var advisorMap = new Dictionary<int, AdvisorInfo>();

            ForEachDataLine(lines, "Advisors", errors, line =>
            {
                var cols = SplitColumns(line, 6);
                int studentId = int.Parse(cols[3]);
                int advisorId = int.Parse(cols[4]);
                advisorMap[studentId] = new AdvisorInfo(advisorId, cols[5]); // last one wins if duplicates
            });

            return advisorMap;
        }

        // ---------- Students (read from the grades file) ----------

        public static List<Student> ParseStudents(string filePath, ErrorLog errors)
            => ParseStudentsFromLines(ReadAllLinesOrLog(filePath, "Students (grades file)", errors), errors);

        public static List<Student> ParseStudentsFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var students = new List<Student>();
            var seen = new HashSet<int>();

            ForEachDataLine(lines, "Students (grades file)", errors, line =>
            {
                var cols = SplitColumns(line, 4);
                int id = int.Parse(cols[3]);
                int gradeLevel = int.Parse(cols[2]);

                if (!seen.Add(id)) return;  // already have this student

                students.Add(new Student
                {
                    FirstName = cols[0],
                    LastName = cols[1],
                    GradeLevel = gradeLevel,
                    StudentId = id
                });
            });

            return students;
        }

        // ---------- Attendance ----------

        public static List<AttendanceRecord> ParseAttendanceCsv(string filePath, ErrorLog errors)
            => ParseAttendanceFromLines(ReadAllLinesOrLog(filePath, "Attendance", errors), errors);

        public static List<AttendanceRecord> ParseAttendanceFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var records = new List<AttendanceRecord>();

            ForEachDataLine(lines, "Attendance", errors, line =>
            {
                var cols = SplitColumns(line, 14);

                // A missing StudentId or Date is a mistake in the source data.
                if (string.IsNullOrWhiteSpace(cols[3]) || string.IsNullOrWhiteSpace(cols[5]))
                {
                    throw new FormatException("missing StudentId or Date");
                }

                int studentId = int.Parse(cols[3]);
                var date = CsvDateParser.Parse(cols[5]);
                var day = cols[6];

                // Only periods 1-7 count. The export also has -08- and -09- columns; they're ignored on purpose.
                for (int i = 7; i <= 13; i++)
                {
                    var code = cols[i].Trim();
                    if (string.IsNullOrWhiteSpace(code)) continue;

                    string type = AttendanceCodeClassifier.Classify(code);
                    if (type == null) continue;  // code from another school

                    records.Add(new AttendanceRecord
                    {
                        StudentId = studentId,
                        Date = date,
                        Day = day,
                        Period = $"-{(i - 6):D2}-",
                        Code = code,
                        Type = type
                    });
                }
            });

            return records;
        }

        // ---------- Grades ----------

        public static List<GradeRecord> ParseGradeCsv(string filePath, ErrorLog errors)
            => ParseGradesFromLines(ReadAllLinesOrLog(filePath, "Grades", errors), errors);

        public static List<GradeRecord> ParseGradesFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var records = new List<GradeRecord>();

            ForEachDataLine(lines, "Grades", errors, line =>
            {
                var cols = SplitColumns(line, 7);

                records.Add(new GradeRecord
                {
                    StudentId = int.Parse(cols[3]),
                    Course = cols[4],
                    Grade = cols[5],
                    Date = CsvDateParser.Parse(cols[6])
                });
            });

            return records;
        }

        // ---------- Schedules ----------

        public static List<ScheduleRecord> ParseScheduleCsv(string filePath, ErrorLog errors)
            => ParseSchedulesFromLines(ReadAllLinesOrLog(filePath, "Schedules", errors), errors);

        public static List<ScheduleRecord> ParseSchedulesFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var records = new List<ScheduleRecord>();

            ForEachDataLine(lines, "Schedules", errors, line =>
            {
                var cols = SplitColumns(line, 8);

                records.Add(new ScheduleRecord
                {
                    StudentId = int.Parse(cols[3]),
                    Period = cols[4],
                    Description = cols[5],
                    Term = cols[7]
                });
            });

            return records;
        }

        // ---------- Total absences ----------
        // This file has no student IDs, only names in the form "Last, First" (in quotes),
        // followed by the number of days absent. It should eventually be refactored elsewhere.

        public static List<StudentTotalAbsences> ParseTotalAbsences(string filePath, ErrorLog errors)
            => ParseTotalAbsencesFromLines(ReadAllLinesOrLog(filePath, "Total absences", errors), errors);

        public static List<StudentTotalAbsences> ParseTotalAbsencesFromLines(IEnumerable<string> lines, ErrorLog errors)
        {
            var rows = new List<StudentTotalAbsences>();

            ForEachDataLine(lines, "Total absences", errors, line =>
            {
                int firstQuote = line.IndexOf('"');
                int secondQuote = firstQuote < 0 ? -1 : line.IndexOf('"', firstQuote + 1);
                if (secondQuote < 0)
                {
                    throw new FormatException("expected the name in quotes, like \"Last, First\"");
                }

                string fullName = line.Substring(firstQuote + 1, secondQuote - firstQuote - 1).Trim();

                string absencePart = line.Substring(secondQuote + 1).Trim();
                if (absencePart.StartsWith(","))
                {
                    absencePart = absencePart.Substring(1).Trim();
                }

                if (!decimal.TryParse(absencePart, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal totalAbsences))
                {
                    throw new FormatException($"days absent '{absencePart}' is not a number");
                }

                var nameParts = fullName.Split(',');
                if (nameParts.Length != 2)
                {
                    throw new FormatException("expected the name as \"Last, First\"");
                }

                rows.Add(new StudentTotalAbsences
                {
                    LastName = nameParts[0].Trim(),
                    FirstName = nameParts[1].Trim(),
                    TotalAbsences = totalAbsences
                });
            });

            return rows;
        }
    }
}