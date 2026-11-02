using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class Student
    {
        public int StudentId { get; set; } // Primary Key
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public int GradeLevel { get; set; }
        public int? AdvisorId { get; set; } // the question mark makes this value nullable
        public string AdvisorName { get; set; }
        public decimal TotalAbsences { get; set; } 

        public static int GetTotalAbsences(int studentId, List<AttendanceRecord> attendance)
        {
            return attendance
                .Where(a => a.StudentId == studentId &&
                            (a.Type == "Excused" || a.Type == "Unexcused"))
                .Count();
        }

    }
}
