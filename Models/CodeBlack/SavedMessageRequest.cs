using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.CodeBlack
{
    public class SavedMessageRequest
    {
        public string messageHeading { get; set; }
        public string messageText { get; set; }
        public string messageImage { get; set; }
        public int incidentType { get; set; }
        public DateTime scheduledExpiry { get; set; }
        public DateTime expiryDate { get; set; }
        public DateTime fromDate { get; set; }
        public string templateType { get; set; }
        public string ccilref { get; set; }
        public string url { get; set; }
        public bool isDisabledTouch { get; set; }
        public bool isBSLMessage { get; set; }
        public object preDefined { get; set; }
        public string templateBGColor { get; set; }
        public string bgColor { get; set; }
        public bool bslMessageEdited { get; set; }
        public int secondsBetweenPages { get; set; }
        public int oisTemplateEnum { get; set; }
        public bool isCodeBlack { get; set; }
        public int codeBlackMessageID { get; set; }
        public string treeID { get; set; }
        public string locationText { get; set; }
        public string locationData { get; set; }
        public string messageTag { get; set; }
        public int messageType { get; set; }
    }
}
