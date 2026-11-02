using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class GradeRecord
    {
        public int GradeId { get; set; } // Primary Key
        public int StudentId { get; set; } // Foreign Key
        public string Course { get; set; }
        public string Grade { get; set; }
        public DateTime Date { get; set; }
    }
}
