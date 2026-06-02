using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SSD.FunctionApp.Models.Feed.DTO;

namespace SSD.FunctionApp.Models.CodeBlack.DTO
{
    public class CodeBlackResultDTO
    {
        [JsonProperty("tenantId")]
        public int TenantId { get; set; }

        [JsonProperty("isCodeBlack")]
        public bool IsCodeBlack { get; set; }

        [JsonProperty("isTracked")]
        public bool IsTracked { get; set; }

        [JsonProperty("feedDetails")]
        public CodeBlackFeedDetailsDTO FeedDetails { get; set; }

        [JsonProperty("trackingEntry")]
        public CodeBlackMessagesIssuedDTO TrackingEntry { get; set; }
    }
}
