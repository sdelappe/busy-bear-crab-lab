using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class ScheduleRecord
    {
        public int ScheduleId { get; set; } // Primary Key
        public int StudentId { get; set; } // Foreign Key
        public string Period { get; set; }
        public string Description { get; set; }
        public string Term { get; set; }
    }
}
