using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace busy_bear_console_app_v3
{
    // Uploads parsed records to SQL Server and loads them back for the reports.
    // Error handling rules:
    //   - Can't connect, or can't load data back: the exception is not caught here.
    //     Main treats it as fatal (exit code 1).
    //   - One record fails to upload: it's logged to the ErrorLog and the rest of the upload continues.
    // Messages identify a failed record by its position in the upload, not by name or student ID,
    // so logs (including CI logs) don't contain personal data.
    internal class SqlServerUploader
    {
        // ---------- Shared helper ----------

        // Opens one connection and runs uploadOne for each record.
        private static void UploadEach<T>(
            string connectionString, List<T> records, string label, ErrorLog errors,
            Action<SqlConnection, T> uploadOne)
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();

            for (int i = 0; i < records.Count; i++)
            {
                try
                {
                    uploadOne(connection, records[i]);
                }
                catch (Exception ex)
                {
                    errors.Add($"{label} upload: record {i + 1} of {records.Count} failed: {ex.Message}");
                }
            }
        }

        // SQL parameters can't be C# null; the database's NULL is DBNull.Value.
        private static object DbValue(object value) => value ?? DBNull.Value;

        // ---------- Uploads ----------

        public static void UploadStudents(string connectionString, List<Student> students, ErrorLog errors)
        {
            UploadEach(connectionString, students, "Student", errors, (connection, student) =>
            {
                using var cmd = new SqlCommand(@"
                    MERGE INTO Students AS target
                    USING (SELECT @StudentId AS StudentId) AS source
                    ON target.StudentId = source.StudentId
                    WHEN MATCHED THEN
                        UPDATE SET FirstName = @FirstName, LastName = @LastName, GradeLevel = @GradeLevel,
                                   AdvisorId = @AdvisorId, AdvisorName = @AdvisorName
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, FirstName, LastName, GradeLevel, AdvisorId, AdvisorName)
                        VALUES (@StudentId, @FirstName, @LastName, @GradeLevel, @AdvisorId, @AdvisorName);", connection);

                cmd.Parameters.AddWithValue("@StudentId", student.StudentId);
                cmd.Parameters.AddWithValue("@FirstName", student.FirstName);
                cmd.Parameters.AddWithValue("@LastName", student.LastName);
                cmd.Parameters.AddWithValue("@GradeLevel", student.GradeLevel);
                cmd.Parameters.AddWithValue("@AdvisorId", DbValue(student.AdvisorId));
                cmd.Parameters.AddWithValue("@AdvisorName", DbValue(student.AdvisorName));
                cmd.ExecuteNonQuery();
            });
        }

        public static void UploadGrades(string connectionString, List<GradeRecord> grades, ErrorLog errors)
        {
            UploadEach(connectionString, grades, "Grade", errors, (connection, grade) =>
            {
                using var cmd = new SqlCommand(@"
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
            });
        }

        public static void UploadAttendance(string connectionString, List<AttendanceRecord> attendance, Guid importId, ErrorLog errors)
        {
            UploadEach(connectionString, attendance, "Attendance", errors, (connection, record) =>
            {
                using var cmd = new SqlCommand(@"
                    MERGE INTO AttendanceRecords AS target
                    USING (SELECT @StudentId AS StudentId, @Date AS Date, @Period AS Period) AS source
                    ON target.StudentId = source.StudentId AND target.Date = source.Date AND target.Period = source.Period
                    WHEN MATCHED THEN
                        UPDATE SET Code = @Code, Type = @Type, Day = @Day, LastImportId = @ImportId
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, Date, Day, Period, Code, Type, LastImportId)
                        VALUES (@StudentId, @Date, @Day, @Period, @Code, @Type, @ImportId);", connection);

                cmd.Parameters.AddWithValue("@StudentId", record.StudentId);
                cmd.Parameters.AddWithValue("@Date", record.Date);
                cmd.Parameters.AddWithValue("@Day", record.Day);
                cmd.Parameters.AddWithValue("@Period", record.Period);
                cmd.Parameters.AddWithValue("@Code", record.Code);
                cmd.Parameters.AddWithValue("@Type", record.Type);
                cmd.Parameters.AddWithValue("@ImportId", importId);
                cmd.ExecuteNonQuery();
            });
        }

        public static void UploadSchedules(string connectionString, List<ScheduleRecord> schedules, Guid importId, ErrorLog errors)
        {
            UploadEach(connectionString, schedules, "Schedule", errors, (connection, schedule) =>
            {
                using var cmd = new SqlCommand(@"
                    MERGE INTO ScheduleRecords AS target
                    USING (SELECT @StudentId AS StudentId, @Period AS Period, @Term AS Term) AS source
                    ON target.StudentId = source.StudentId
                       AND target.Period = source.Period
                       AND target.Term = source.Term
                    WHEN MATCHED THEN
                        UPDATE SET Description = @Description, LastImportId = @ImportId
                    WHEN NOT MATCHED THEN
                        INSERT (StudentId, Period, Description, Term, LastImportId)
                        VALUES (@StudentId, @Period, @Description, @Term, @ImportId);", connection);

                cmd.Parameters.AddWithValue("@StudentId", schedule.StudentId);
                cmd.Parameters.AddWithValue("@Period", schedule.Period);
                cmd.Parameters.AddWithValue("@Description", schedule.Description);
                cmd.Parameters.AddWithValue("@Term", schedule.Term);
                cmd.Parameters.AddWithValue("@ImportId", importId);
                cmd.ExecuteNonQuery();
            });
        }

        // The total absences file has no student IDs, so students are matched by name.
        // This should eventually be refactored.
        public static void UpdateStudentAbsences(string connectionString, List<StudentTotalAbsences> totalAbsences, ErrorLog errors)
        {
            UploadEach(connectionString, totalAbsences, "Total absences", errors, (connection, row) =>
            {
                using var cmd = new SqlCommand(@"
                    UPDATE Students
                    SET TotalAbsences = @TotalAbsences
                    WHERE UPPER(LastName) = UPPER(@LastName)
                      AND UPPER(FirstName) = UPPER(@FirstName);", connection);

                var total = cmd.Parameters.Add("@TotalAbsences", SqlDbType.Decimal);
                total.Precision = 10;
                total.Scale = 2;
                total.Value = row.TotalAbsences;
                cmd.Parameters.Add("@LastName", SqlDbType.NVarChar, 100).Value = row.LastName;
                cmd.Parameters.Add("@FirstName", SqlDbType.NVarChar, 100).Value = row.FirstName;

                int updated = cmd.ExecuteNonQuery();
                if (updated == 0)
                {
                    throw new InvalidOperationException("no student with that name");
                }
            });
        }

        // ---------- Stale rows (rows the current import didn't see) ----------

        // A table name can't be a SQL parameter, so it's checked against this list
        // before it's put into the SQL text. That keeps the query safe from injection.
        private static readonly HashSet<string> MirroredTables =
            new HashSet<string> { "AttendanceRecords", "ScheduleRecords" };

        private static string CheckedTable(string table)
        {
            if (!MirroredTables.Contains(table))
            {
                throw new ArgumentException($"{table} is not a mirrored table");
            }
            return table;
        }

        public static (int Stale, int Total) CountStaleRows(string connectionString, string table, Guid importId)
        {
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand($@"
                SELECT SUM(CASE WHEN LastImportId IS NULL OR LastImportId <> @ImportId THEN 1 ELSE 0 END),
                       COUNT(*)
                FROM dbo.{CheckedTable(table)};", conn);
            cmd.Parameters.AddWithValue("@ImportId", importId);

            using var reader = cmd.ExecuteReader();
            reader.Read();
            int stale = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);  // SUM of an empty table is NULL
            return (stale, reader.GetInt32(1));
        }

        public static int DeleteStaleRows(string connectionString, string table, Guid importId)
        {
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand($@"
                DELETE FROM dbo.{CheckedTable(table)}
                WHERE LastImportId IS NULL OR LastImportId <> @ImportId;", conn);
            cmd.Parameters.AddWithValue("@ImportId", importId);
            return cmd.ExecuteNonQuery();
        }


        // ---------- Loads ----------
        // No try/catch here on purpose: if the data can't be read back,
        // the reports would be empty or wrong, so the run must stop.

        public static List<Student> LoadStudents(string connectionString)
        {
            var result = new List<Student>();
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT StudentId, FirstName, LastName, GradeLevel, AdvisorId, AdvisorName, TotalAbsences FROM Students", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add(new Student
                {
                    StudentId = reader.GetInt32(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    GradeLevel = reader.GetInt32(3),
                    AdvisorId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    AdvisorName = reader.IsDBNull(5) ? null : reader.GetString(5),
                    TotalAbsences = reader.IsDBNull(6) ? 0m : reader.GetDecimal(6)
                });
            }
            return result;
        }

        public static List<GradeRecord> LoadGrades(string connectionString)
        {
            var result = new List<GradeRecord>();
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT StudentId, Course, Grade, Date FROM GradeRecords", conn);
            using var reader = cmd.ExecuteReader();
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
            return result;
        }

        public static List<AttendanceRecord> LoadAttendance(string connectionString)
        {
            var result = new List<AttendanceRecord>();
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT StudentId, Date, Day, Period, Code, Type FROM AttendanceRecords", conn);
            using var reader = cmd.ExecuteReader();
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
            return result;
        }

        public static List<ScheduleRecord> LoadSchedules(string connectionString)
        {
            var result = new List<ScheduleRecord>();
            using var conn = new SqlConnection(connectionString);
            conn.Open();
            using var cmd = new SqlCommand("SELECT StudentId, Period, Description, Term FROM ScheduleRecords", conn);
            using var reader = cmd.ExecuteReader();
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
            return result;
        }
    }
}