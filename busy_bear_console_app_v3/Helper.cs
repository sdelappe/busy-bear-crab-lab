using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class Helper
    {
        public static Dictionary<DateTime, int> GetDailyAbsencesForStudent(int studentId, List<AttendanceRecord> attendanceRecords)
        {
            return attendanceRecords
                .Where(a => a.StudentId == studentId && (a.Type == "Excused" || a.Type == "Unexcused"))
                .GroupBy(a => a.Date.Date)
                .ToDictionary(g => g.Key, g => g.Count());
        }
    }
}
