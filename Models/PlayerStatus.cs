using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models
{
    internal class PlayerStatus
    {
        public int? id { get; set; }
        public string deviceId { get; set; }
        public DateTime? dataReceivedTimestamp { get; set; }
        public DateTime? measureTimestamp { get; set; }
        public int? criticalityState { get; set; }
        public int? measureId { get; set; }
        public decimal? measureValue { get; set; }
        public int? dataMessageId { get; set; }
    }
}
