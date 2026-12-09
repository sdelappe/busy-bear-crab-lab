using System.Collections.Generic;

namespace busy_bear_console_app_v3
{
    // Classifies attendance values in the form [TYPE]-[REASON], for example "T-UX".
    // Codes come from the school's Absence Type and Absence Reason lists.
    // A value with any other type or reason comes from another school and is ignored (null).
    internal static class AttendanceCodeClassifier
    {
        private static readonly Dictionary<string, string> CategoryByType = new Dictionary<string, string>
        {
            ["E"] = "Excused",    // Absent excused
            ["S"] = "Excused",    // Suspension
            ["X"] = "Excused",    // Expulsion
            ["O"] = "Excused",    // Other absence, school related (counted as excused, decided 2026-12-09)
            ["U"] = "Unexcused",  // Absent unexcused
            ["W"] = "Unexcused",  // Teacher entered absence
            ["L"] = "Tardy",      // Teacher entered tardy
            ["R"] = "Tardy",      // Tardy excused
            ["T"] = "Tardy",      // Tardy unexcused
        };

        private static readonly HashSet<string> ValidReasons = new HashSet<string>
        {
            "AA", "AP", "AR", "AS",
            "BD", "BL",
            "CA", "CB", "CF", "CN", "CT", "CW",
            "D", "DF", "DL", "DN", "DR", "DT",
            "E", "EA", "ER", "EX",
            "F", "FB", "FE", "FN", "FT", "FV",
            "GC",
            "HA", "HC", "HD", "HF", "HH", "HI", "HO", "HP", "HR", "HS",
            "I", "IA", "IN", "IS",
            "JS",
            "M", "MB", "MH",
            "NB", "NR",
            "O", "OR", "OT",
            "PC", "PE", "PL", "PN", "PO", "PP", "PR", "PT",
            "Q", "QC",
            "R", "RR", "RS",
            "SA", "SD", "SL", "SP",
            "T", "TB", "TP", "TR", "TS", "TU",
            "UX",
            "VP",
            "W", "WD", "WE", "WS", "WT",
        };

        public static string Classify(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            var parts = value.Trim().Split('-');
            if (parts.Length > 2) return null;

            var type = parts[0];
            var reason = parts.Length == 2 ? parts[1] : "";

            if (!CategoryByType.TryGetValue(type, out var category)) return null;
            if (reason != "" && !ValidReasons.Contains(reason)) return null;

            return category;
        }
    }
}