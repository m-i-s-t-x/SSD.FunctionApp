using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.CodeBlack.WEBAPIResponse
{
    public class Response
    {
        public int id { get; set; }
        public string incidentRef { get; set; }
        public int messageType { get; set; }
        public string messageTag { get; set; }
        public string messageHeading { get; set; }
        public string messageHeadingShort { get; set; }
        public string messageHeadingExtraShort { get; set; }
        public string messageText { get; set; }
        public string messageTextShort { get; set; }
        public string messageImage { get; set; }
        public int incidentType { get; set; }
        public string incidentTypeString { get; set; }
        public string locationText { get; set; }
        public string locationListShort { get; set; }
        public string locationList { get; set; }
        public string locationData { get; set; }
        public object originalLocationData { get; set; }
        public object locationObjectData { get; set; }
        public string messageData { get; set; }
        public DateTime scheduledExpiry { get; set; }
        public DateTime expiryDate { get; set; }
        public string expiryDateToGo { get; set; }
        public string expiryMinToGo { get; set; }
        public string showFlag { get; set; }
        public DateTime fromDate { get; set; }
        public string fromDateGone { get; set; }
        public string submitDateGone { get; set; }
        public string expiryDateGone { get; set; }
        public string toPublishDate { get; set; }
        public int userID { get; set; }
        public int templateType { get; set; }
        public int treeID { get; set; }
        public string ccilref { get; set; }
        public DateTime sendDate { get; set; }
        public int messageRevision { get; set; }
        public int inheritedFrom { get; set; }
        public int messageStatus { get; set; }
        public int lockUserID { get; set; }
        public DateTime lockTimestamp { get; set; }
        public int jobID { get; set; }
        public int originalMessageID { get; set; }
        public object lockUserName { get; set; }
        public object tocName { get; set; }
        public string url { get; set; }
        public bool isDisabledTouch { get; set; }
        public bool showMap { get; set; }
        public object mediaID { get; set; }
        public object imageFullPath { get; set; }
        public int numberOfRecords { get; set; }
        public bool isBSLMessage { get; set; }
        public object preDefined { get; set; }
        public object templateBGColor { get; set; }
        public object mediaName { get; set; }
        public object bslMessageID { get; set; }
        public string bgColor { get; set; }
        public bool bslMessageEdited { get; set; }
        public object createdUser { get; set; }
        public int secondsBetweenPages { get; set; }
        public int oisTemplateEnum { get; set; }
        public object dateInfo { get; set; }
        public object introOverview { get; set; }
        public object whatWeKnow { get; set; }
        public object actionsTaken { get; set; }
        public object locationName { get; set; }
        public object whatYouCanDo { get; set; }
        public object image0 { get; set; }
        public object image1 { get; set; }
        public object image2 { get; set; }
        public object image3 { get; set; }
        public object image4 { get; set; }
        public object image5 { get; set; }
        public object imageName0 { get; set; }
        public object imageName1 { get; set; }
        public object imageName2 { get; set; }
        public object imageName3 { get; set; }
        public object imageName4 { get; set; }
        public object imageName5 { get; set; }
        public object startDisruptionDate { get; set; }
        public object endDisruptionDate { get; set; }
        public bool isCodeBlack { get; set; }
        public int codeBlackMessageID { get; set; }
    }

    public class Result
    {
        public Response response { get; set; }
        public int recordsCount { get; set; }
        public string error { get; set; }
        public int httpStatusCode { get; set; }
    }

    public class Root
    {
        public Result result { get; set; }
        public object targetUrl { get; set; }
        public bool success { get; set; }
        public object error { get; set; }
        public bool unAuthorizedRequest { get; set; }
        public bool __abp { get; set; }
    }
}
