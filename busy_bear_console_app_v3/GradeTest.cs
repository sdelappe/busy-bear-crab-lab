using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class GradeTest
    {
        public static void ParseAndPrintStudentInfo(string filePath)
        {
            var lines = File.ReadAllLines(filePath);

            for (int i = 0; i < lines.Length - 2; i++)
            {
                var line = lines[i];

                if (string.IsNullOrWhiteSpace(line)) continue;

                // Check for student name/GPA line (heuristic: two comma-separated values followed by another pair)
                var parts = line.Split(',');
                if (parts.Length >= 4 && !line.Contains("Per"))
                {
                    string student1Name = parts[0].Trim();
                    string student1Gpa = parts[1].Trim();
                    string student2Name = parts[2].Trim();
                    string student2Gpa = parts[3].Trim();

                    Console.WriteLine($"\nStudent 1: {student1Name}, GPA: {student1Gpa}");
                    Console.WriteLine("Schedule:");

                    var dataLine = lines[i + 2];
                    var dataParts = dataLine.Split(',');

                    for (int j = 0; j < 7; j++)
                    {
                        int offset = j * 1; // column offset per data point
                        string per = dataParts[j * 7 + 0].Trim();
                        string subject = dataParts[j * 7 + 1].Trim();
                        string teacher = dataParts[j * 7 + 2].Trim();
                        string grd = dataParts[j * 7 + 3].Trim();
                        string pct = dataParts[j * 7 + 4].Trim();
                        string abs = dataParts[j * 7 + 5].Trim();
                        string trd = dataParts[j * 7 + 6].Trim();

                        Console.WriteLine($"  Period {per}: {subject} with {teacher}, Grade: {grd}, %: {pct}, Abs: {abs}, Trd: {trd}");
                    }

                    Console.WriteLine($"\nStudent 2: {student2Name}, GPA: {student2Gpa}");
                    Console.WriteLine("Schedule:");

                    for (int j = 0; j < 7; j++)
                    {
                        int start = 7 * 2 + 1 + j * 7; // account for 7 fields + 1 blank + next student
                        if (start + 6 >= dataParts.Length) break;

                        string per = dataParts[start + 0].Trim();
                        string subject = dataParts[start + 1].Trim();
                        string teacher = dataParts[start + 2].Trim();
                        string grd = dataParts[start + 3].Trim();
                        string pct = dataParts[start + 4].Trim();
                        string abs = dataParts[start + 5].Trim();
                        string trd = dataParts[start + 6].Trim();

                        Console.WriteLine($"  Period {per}: {subject} with {teacher}, Grade: {grd}, %: {pct}, Abs: {abs}, Trd: {trd}");
                    }

                    i += 5; // Skip the next 5 lines (headers, data, blanks, date line)
                }
            }
        }
    }
}
