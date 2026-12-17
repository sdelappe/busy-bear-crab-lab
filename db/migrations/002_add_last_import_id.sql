-- 002: Track which import last saw each attendance and schedule row,
-- so rows that disappear from an export can be found and removed.
-- Idempotent: each column is only added if it doesn't exist yet.

IF COL_LENGTH('dbo.AttendanceRecords', 'LastImportId') IS NULL
    ALTER TABLE dbo.AttendanceRecords ADD LastImportId uniqueidentifier NULL;

IF COL_LENGTH('dbo.ScheduleRecords', 'LastImportId') IS NULL
    ALTER TABLE dbo.ScheduleRecords ADD LastImportId uniqueidentifier NULL;
