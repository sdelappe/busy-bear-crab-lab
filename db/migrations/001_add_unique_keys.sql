-- 001: Enforce each table's natural key, so the database itself rejects duplicates.
-- Idempotent: each constraint is only added if it doesn't exist yet, so this is safe to run again.
-- Requires that no duplicates exist (checked 2026-12-11: none).

IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_ScheduleRecords_Student_Period_Term')
    ALTER TABLE dbo.ScheduleRecords
        ADD CONSTRAINT UQ_ScheduleRecords_Student_Period_Term UNIQUE (StudentId, Period, Term);

IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_GradeRecords_Student_Course')
    ALTER TABLE dbo.GradeRecords
        ADD CONSTRAINT UQ_GradeRecords_Student_Course UNIQUE (StudentId, Course);

IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'UQ_AttendanceRecords_Student_Date_Period')
    ALTER TABLE dbo.AttendanceRecords
        ADD CONSTRAINT UQ_AttendanceRecords_Student_Date_Period UNIQUE (StudentId, [Date], Period);
