using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace SSD.FunctionApp.Models.Feed.DTO
{
    public class CodeBlackFeedDetailsDTO
    {
        [JsonProperty("isCodeBlack")]
        public bool IsCodeBlack { get; set; }

        [JsonProperty("disruptionDetail")]
        public string DisruptionDetail { get; set; }

        [JsonProperty("summary")]
        public string Summary { get; set; }
    }
}
