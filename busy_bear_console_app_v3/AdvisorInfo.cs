using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace busy_bear_console_app_v3
{
    internal class AdvisorInfo
    {
        public int AdvisorId { get; set; }
        public string AdvisorName { get; set; }

        public AdvisorInfo(int advisorId, string advisorName)
        {
            AdvisorId = advisorId;
            AdvisorName = advisorName;
        }
    }
}
