using System;
using System.Collections.Generic;
using System.Text;

namespace SSD.FunctionApp.Models.CodeBlack.DTO
{
    /*
        Keep in-sync with: `SSD.CodeBlack.DTO.CodeBlackMessagesIssuedDTO`
     */
    public class CodeBlackMessagesIssuedDTO
    {
        public int Id { get; set; }

        public int TenantID { get; set; }

        public int MessageID { get; set; }

        public DateTime CreationTime { get; set; }
    }
}
