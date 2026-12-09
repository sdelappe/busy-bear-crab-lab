using System;
using System.Collections.Generic;
using System.Text;
using System.Globalization;

namespace busy_bear_console_app_v3
{
    internal static class CsvDateParser
    {
        private static readonly string[] Formats = { "M/d/yyyy", "MM/dd/yyyy" };

        public static DateTime Parse(string text)
        {
            return DateTime.ParseExact(
                text.Trim(),
                Formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
        }
    }
}
