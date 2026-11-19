using MigraDoc.DocumentObjectModel.Tables;
using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class SqlServerUploader
    {
        public static void UploadStudents(string connectionString, List<Student> students) 
        { 
            int? currentStudentID = null;

            try 
            { 
                using (var connection = new SqlConnection(connectionString)) 
                { 
                    connection.Open();
                    foreach (var student in students)
                    {
                        try
                        {
                            currentStudentID = student.StudentId;

                            var cmd = new SqlCommand(@" 
                            MERGE INTO Students AS target 
                            USING (SELECT @StudentId AS StudentId) AS source 
                            ON target.StudentId = source.StudentId 
                            WHEN MATCHED THEN 
                                UPDATE SET FirstName = @FirstName, LastName = @LastName, GradeLevel = @GradeLevel, AdvisorId = @AdvisorId, AdvisorName = @AdvisorName 
                            WHEN NOT MATCHED THEN 
                                INSERT (StudentId, FirstName, LastName, GradeLevel, AdvisorId, AdvisorName) 
                                VALUES (@StudentId, @FirstName, @LastName, @GradeLevel, @AdvisorId, @AdvisorName);", connection);
                            cmd.Parameters.AddWithValue("@StudentId", student.StudentId);
                            cmd.Parameters.AddWithValue("@FirstName", student.FirstName);
                            cmd.Parameters.AddWithValue("@LastName", student.LastName);
                            cmd.Parameters.AddWithValue("@GradeLevel", student.GradeLevel);
                            cmd.Parameters.AddWithValue("@AdvisorId", student.AdvisorId);
                            cmd.Parameters.AddWithValue("@AdvisorName", student.AdvisorName);
                            cmd.ExecuteNonQuery();
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(
                                $"SQL Error uploading student {student.StudentId} " +
                                $"{student.FirstName} {student.LastName}: {ex.Message}");
                        }
                    }
                } 
            } 
            catch (Exception ex) 
            { 
                Console.WriteLine($"SQL Error in UploadStudents for student ID {currentStudentID}: " + ex.Message); 
            } 
        }

        public static void UploadGrades(string connectionString, List<GradeRecord> grades)
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    foreach (var grade in grades)
                    {
                        var cmd = new SqlCommand(@"
                    MERGE INTO GradeRecords AS target
                    USING (SELECT @StudentId AS StudentId, @Course AS Course) AS source
                    ON target.StudentId = source.StudentId AND target.Course = source.Course
                    WHEN MATCHED THEN
                        UPDATE SET Grade = @Grade, Date = @Date
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, Course, Grade, Date)
                        VALUES (@StudentId, @Course, @Grade, @Date);", connection);

                        cmd.Parameters.AddWithValue("@StudentId", grade.StudentId);
                        cmd.Parameters.AddWithValue("@Course", grade.Course);
                        cmd.Parameters.AddWithValue("@Grade", grade.Grade);
                        cmd.Parameters.AddWithValue("@Date", grade.Date);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("SQL Error in UploadGrades: " + ex.Message);
            }
        }

        public static void UploadAttendance(string connectionString, List<AttendanceRecord> attendance)
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    foreach (var record in attendance)
                    {
                        var cmd = new SqlCommand(@"
                    MERGE INTO AttendanceRecords AS target
                    USING (SELECT @StudentId AS StudentId, @Date AS Date, @Period AS Period) AS source
                    ON target.StudentId = source.StudentId AND target.Date = source.Date AND target.Period = source.Period
                    WHEN MATCHED THEN
                        UPDATE SET Code = @Code, Type = @Type, Day = @Day
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, Date, Day, Period, Code, Type)
                        VALUES (@StudentId, @Date, @Day, @Period, @Code, @Type);", connection);

                        cmd.Parameters.AddWithValue("@StudentId", record.StudentId);
                        cmd.Parameters.AddWithValue("@Date", record.Date);
                        cmd.Parameters.AddWithValue("@Day", record.Day);
                        cmd.Parameters.AddWithValue("@Period", record.Period);
                        cmd.Parameters.AddWithValue("@Code", record.Code);
                        cmd.Parameters.AddWithValue("@Type", record.Type);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("SQL Error in UploadAttendance: " + ex.Message);
            }
        }

        public static void UploadSchedules(string connectionString, List<ScheduleRecord> schedules)
        {
            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    foreach (var schedule in schedules)
                    {
                        try
                        {
                            var cmd = new SqlCommand(@"
                    MERGE INTO ScheduleRecords AS target
                    USING (SELECT @StudentId AS StudentId, @Period AS Period) AS source
                    ON target.StudentId = source.StudentId AND target.Period = source.Period
                    WHEN MATCHED THEN
                        UPDATE SET Description = @Description, Term = @Term
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, Period, Description, Term)
                        VALUES (@StudentId, @Period, @Description, @Term);", connection);

                            cmd.Parameters.AddWithValue("@StudentId", schedule.StudentId);
                            cmd.Parameters.AddWithValue("@Period", schedule.Period);
                            cmd.Parameters.AddWithValue("@Description", schedule.Description);
                            cmd.Parameters.AddWithValue("@Term", schedule.Term);
                            cmd.ExecuteNonQuery();
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine(
                                $"SQL Error uploading schedule for " +
                                $"StudentId {schedule.StudentId}, " +
                                $"Period {schedule.Period}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("SQL Error in UploadSchedules: " + ex.Message);
            }
        }

        public static List<Student> LoadStudents(string connectionString)
        {
            var result = new List<Student>();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT StudentId, FirstName, LastName, GradeLevel, AdvisorId, AdvisorName, TotalAbsences FROM Students", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new Student
                            {
                                StudentId = reader.GetInt32(0),
                                FirstName = reader.GetString(1),
                                LastName = reader.GetString(2),
                                GradeLevel = reader.GetInt32(3),
                                AdvisorId = reader.GetInt32(4),
                                AdvisorName = reader.GetString(5),
                                TotalAbsences = reader.IsDBNull(6)
                                    ? 0m
                                    : reader.GetDecimal(6)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading students: " + ex.Message);
            }
            return result;
        }

        public static List<GradeRecord> LoadGrades(string connectionString)
        {
            var result = new List<GradeRecord>();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT StudentId, Course, Grade, Date FROM GradeRecords", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new GradeRecord
                            {
                                StudentId = reader.GetInt32(0),
                                Course = reader.GetString(1),
                                Grade = reader.GetString(2),
                                Date = reader.GetDateTime(3)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading grades: " + ex.Message);
            }
            return result;
        }

        public static List<AttendanceRecord> LoadAttendance(string connectionString)
        {
            var result = new List<AttendanceRecord>();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT StudentId, Date, Day, Period, Code, Type FROM AttendanceRecords", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new AttendanceRecord
                            {
                                StudentId = reader.GetInt32(0),
                                Date = reader.GetDateTime(1),
                                Day = reader.GetString(2),
                                Period = reader.GetString(3),
                                Code = reader.GetString(4),
                                Type = reader.GetString(5)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading attendance: " + ex.Message);
            }
            return result;
        }

        public static List<ScheduleRecord> LoadSchedules(string connectionString)
        {
            var result = new List<ScheduleRecord>();
            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (var cmd = new SqlCommand("SELECT StudentId, Period, Description, Term FROM ScheduleRecords", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            result.Add(new ScheduleRecord
                            {
                                StudentId = reader.GetInt32(0),
                                Period = reader.GetString(1),
                                Description = reader.GetString(2),
                                Term = reader.GetString(3)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error loading schedules: " + ex.Message);
            }
            return result;
        }


        // This is a silly method that is used to update students' total absences based on a csv file that does not contain their student ID. It should be refactored
        public static void UpdateStudentAbsences(string connectionString, List<StudentTotalAbsences> totalAbsences)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();

                using (var cmd = new SqlCommand(@"
            UPDATE Students
            SET TotalAbsences = @TotalAbsences
            WHERE UPPER(LastName) = UPPER(@LastName)
              AND UPPER(FirstName) = UPPER(@FirstName);
        ", connection))
                {
                    cmd.Parameters.Add("@TotalAbsences", SqlDbType.Decimal);
                    cmd.Parameters["@TotalAbsences"].Precision = 10;  // match your DB definition
                    cmd.Parameters["@TotalAbsences"].Scale = 2;      // adjust if needed
                    cmd.Parameters.Add("@LastName", SqlDbType.NVarChar, 100);
                    cmd.Parameters.Add("@FirstName", SqlDbType.NVarChar, 100);

                    foreach (var row in totalAbsences)
                    {
                        cmd.Parameters["@TotalAbsences"].Value = row.TotalAbsences;
                        cmd.Parameters["@LastName"].Value = row.LastName;
                        cmd.Parameters["@FirstName"].Value = row.FirstName;

                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
