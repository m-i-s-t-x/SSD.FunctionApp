using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.CodeBlack
{
    public class CodeBlackTenant
    {
        public int ID { get; set; }
        public string TenantName { get; set; }
        public string TOCCode { get; set; }
        public string FeedURL { get; set; }
    }
}
