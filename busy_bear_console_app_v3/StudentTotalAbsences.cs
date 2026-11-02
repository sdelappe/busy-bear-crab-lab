using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class StudentTotalAbsences
    {
        // This is a silly class that should absolutely be refactored elsewhere in this project
        // It is used to update the students' total absences using the csv file that does not contain their student ID

        public string LastName { get; set; }
        public string FirstName { get; set; }
        public decimal TotalAbsences { get; set; }
    }
}
