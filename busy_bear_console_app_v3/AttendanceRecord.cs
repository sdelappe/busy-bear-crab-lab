using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class AttendanceRecord
    {
        public int AttendanceId { get; set; } // Primary Key
        public int StudentId { get; set; } // Foreign Key
        public DateTime Date { get; set; }
        public string Day { get; set; }
        public string Period { get; set; }
        public string Code { get; set; }
        public string Type { get; set; } // Tardy, Excused, Unexcused
    }
}
