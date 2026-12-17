using System;

namespace busy_bear_console_app_v3
{
    public enum CleanupDecision
    {
        Delete,             // safe to remove the stale rows
        SkipAfterErrors,    // the export had errors (already logged), so keep everything
        RefuseEmptyExport,  // the export had no records; never wipe a table from an empty export
        RefuseTooLarge      // the deletion is suspiciously large and the override isn't set
    }

    // Attendance and schedules mirror their export: rows that weren't in the latest import are removed.
    // Removal only happens when it's clearly safe.
    internal static class StaleRowCleanup
    {
        public const int MaxDeleteRows = 100;
        public const int MaxDeletePercent = 25;

        // "Too large" means BOTH more than MaxDeleteRows rows AND more than MaxDeletePercent of the table,
        // so small tables early in the year can still be corrected freely.
        public static CleanupDecision Decide(
            int recordsInExport, bool hadErrors, int staleRows, int totalRows, bool allowLargeDelete)
        {
            if (hadErrors) return CleanupDecision.SkipAfterErrors;
            if (recordsInExport == 0) return CleanupDecision.RefuseEmptyExport;

            bool tooLarge = staleRows > MaxDeleteRows
                         && staleRows * 100 > totalRows * MaxDeletePercent;
            if (tooLarge && !allowLargeDelete) return CleanupDecision.RefuseTooLarge;

            return CleanupDecision.Delete;
        }

        // Counts the stale rows, applies the decision, and reports the result.
        public static void Run(
            string connectionString, string table, string label, int recordsInExport, bool hadErrors,
            Guid importId, bool allowLargeDelete, ErrorLog errors)
        {
            var (stale, total) = SqlServerUploader.CountStaleRows(connectionString, table, importId);

            switch (Decide(recordsInExport, hadErrors, stale, total, allowLargeDelete))
            {
                case CleanupDecision.Delete:
                    if (stale > 0)
                    {
                        int deleted = SqlServerUploader.DeleteStaleRows(connectionString, table, importId);
                        Console.WriteLine($"{label}: removed {deleted} row(s) no longer in the export.");
                    }
                    break;

                case CleanupDecision.SkipAfterErrors:
                    Console.WriteLine($"{label}: kept rows missing from the export, because the export had errors.");
                    break;

                case CleanupDecision.RefuseEmptyExport:
                    errors.Add($"{label}: the export has no records, so no rows were removed");
                    break;

                case CleanupDecision.RefuseTooLarge:
                    errors.Add($"{label}: refused to remove {stale} of {total} rows (more than {MaxDeleteRows} rows " +
                               $"and more than {MaxDeletePercent}%); set BUSYBEAR_ALLOW_LARGE_DELETE=1 to allow it");
                    break;
            }
        }
    }
}