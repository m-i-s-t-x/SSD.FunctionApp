using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models
{
    public class VideoConversion
    {
        public string ID { get; set; }
        public string InputFileName { get; set; }
        public string OutputFilename { get; set; }
        public string OutputContainer { get; set; }
        public IList<Result> Results { get; set; }
    }
}
