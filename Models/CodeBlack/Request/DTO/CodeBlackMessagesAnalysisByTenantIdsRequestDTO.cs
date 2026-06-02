using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.CodeBlack.Request.DTO
{
    public class CodeBlackMessagesAnalysisByTenantIdsRequestDTO
    {
        public List<int> TenantIds { get; set; }
    }
}
