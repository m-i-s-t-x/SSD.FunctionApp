using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.IncidentsFeed
{
    public class Incident
    {
        public string colour { get; set; }
        public string csl2status { get; set; }
        public string csl2status_desc { get; set; }
        public string id { get; set; }
        public string operator_code { get; set; }
        public string steadystate_periodicity { get; set; }
        public string timestamp { get; set; }
        public string version { get; set; }
        public string summary { get; set; }
        public Details details { get; set; }
        public string further_info { get; set; }
        public object marketing_info { get; set; }
        public string internal_info { get; set; }
    }
}
