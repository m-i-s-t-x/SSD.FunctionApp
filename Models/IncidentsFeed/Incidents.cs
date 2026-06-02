using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.IncidentsFeed
{
    public class Incidents
    {
        public string count { get; set; }
        public string type { get; set; }
        public string last_updated { get; set; }
        public List<Incident> incident { get; set; }
    }
}
