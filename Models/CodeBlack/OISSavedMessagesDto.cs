using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SSD.FunctionApp.Models.CodeBlack
{
	public class OISSavedMessagesDto
	{
		public int Id { get; set; }
		public string IncidentRef { set; get; }
		public int MessageType { set; get; }

		public string MessageTag { set; get; }

		public string MessageHeading { set; get; }

		public string MessageHeadingShort
		{
			get { return GetShortText(MessageHeading, 64); }
		}

		public string MessageHeadingExtraShort
		{
			get { return GetShortText(MessageHeading, 40); }
		}

		public string MessageText { set; get; }

		public string MessageTextShort
		{
			get { return GetShortText(MessageText, 64); }
		}

		public string MessageImage { set; get; }

		public int IncidentType { set; get; }

		public string IncidentTypeString
		{
			get { return ((IncidentType).ToString()); }
		}

		//private NRLocationCol _locations;
		//public NRLocationCol Locations
		//{
		//	set { _locations = value; }
		//	get { return _locations; }
		//}

		public string LocationText { set; get; }

		public string LocationListShort
		{
			get
			{
				string hResult = string.Empty;
				if (string.IsNullOrWhiteSpace(LocationText))
				{
					return hResult;
				}
				if (LocationText.Contains(Convert.ToString((char)215)))
					hResult = LocationText.Substring(0, LocationText.IndexOf((char)215));
				else
					hResult = LocationText;

				if (hResult.Length <= 40)
					return hResult;
				else
				{
					int iPos = 0;
					for (int i = 0; i <= 40; i++)
					{
						if (LocationText.Substring(i, 1) == " ")
						{
							iPos = i;
						}
						if (iPos > 0)
							hResult = LocationText.Substring(0, iPos);
					}
				}
				return hResult;
			}
		}

		public string LocationList
		{
			get
			{
				if (string.IsNullOrWhiteSpace(LocationText))
				{
					return null;
				}
				return LocationText.Replace((char)215, (char)44);
			}
		}
		private string _locationData = string.Empty;

		public string LocationData { get; set; }

		public string OriginalLocationData { set; get; }

		public string LocationObjectData { set; get; }

		public string MessageData
		{
			get
			{
				if (MessageImage != null && MessageImage.Length > 0)
				{
					//string imagePath = ConfigurationManager.AppSettings["MessageImagePhysicalPath"];
					//if (false == imagePath.EndsWith(@"\"))
					//	imagePath += @"\";
					//return MessageHeading + (char)215 + MessageText + (char)215 + imagePath + MessageImage;
					return MessageHeading + (char)215 + MessageText + (char)215 + MessageImage;

				}
				else
					return MessageHeading + (char)215 + MessageText;
			}
		}

		public DateTime ScheduledExpiry { set; get; } = Convert.ToDateTime("01/01/1753 00:00:00");

		public DateTime ExpiryDate { set; get; }

		public string ExpiryDateToGo
		{
			get
			{
				TimeSpan dateDiff = (ExpiryDate - DateTime.Now.ToUniversalTime());
				string hResult = "Exp";

				if (dateDiff.Days >= 1)
					hResult = dateDiff.Days + 1 + " days";
				else if (dateDiff.Days == 1)
					hResult = dateDiff.Days + " day";
				else if (dateDiff.Hours >= 1)
					hResult = dateDiff.Hours + 1 + " hrs";
				else if (dateDiff.Hours == 1)
					hResult = dateDiff.Hours + " hr";
				else if (dateDiff.Minutes > 1)
					hResult = dateDiff.Minutes + 1 + " mins";
				else if (dateDiff.Minutes <= 1)
					hResult = "1 min";
				return hResult;
			}
		}

		public string ExpiryMinToGo
		{
			get
			{
				TimeSpan dateDiff = (ExpiryDate - DateTime.Now.ToUniversalTime());
				string hResult = "Exp";

				if (dateDiff.Days >= 1)
					hResult = "99";
				else if (dateDiff.Days == 1)
					hResult = "99";
				else if (dateDiff.Hours >= 1)
					hResult = "99";
				else if (dateDiff.Hours == 1)
					hResult = "99";
				else if (dateDiff.Minutes > 1)
					hResult = (dateDiff.Minutes + 1).ToString();
				else if (dateDiff.Minutes <= 1)
					hResult = "1";
				return hResult;
			}
		}

		public string ShowFlag
		{
			get
			{
				int expiryLimit = 5;
				if ((ExpiryDate - DateTime.Now.ToUniversalTime()).TotalMinutes <= expiryLimit)
					return "expiryFlag";

				if (TemplateType == 5)
				{
					int refreshLimit = 5;
					if ((DateTime.Now.ToUniversalTime() - SendDate).TotalMinutes >= refreshLimit)
						return "refreshFlag";
				}
				return "expiryBlank";
			}
		}

		public DateTime FromDate { set; get; } = Convert.ToDateTime("01/01/1753 00:00:00");

		public string FromDateGone
		{
			get
			{
				TimeSpan dateDiff = (DateTime.Now.ToUniversalTime() - SendDate);
				string hResult = string.Empty;

				if (dateDiff.Days > 1)
					hResult = "> " + dateDiff.Days + " days ago";
				else if (dateDiff.Days == 1)
					hResult = "> " + dateDiff.Days + " day ago";
				else if (dateDiff.Hours > 1)
					hResult = dateDiff.Hours + " hrs ago";
				else if (dateDiff.Hours == 1)
					hResult = dateDiff.Hours + " hr ago";
				else if (dateDiff.Minutes > 1)
					hResult = dateDiff.Minutes + " mins ago";
				else if (dateDiff.Minutes <= 1)
					hResult = "1 min ago";
				return hResult;
			}
		}

		public string SubmitDateGone
		{
			get
			{
				TimeSpan dateDiff = (DateTime.Now.ToUniversalTime() - SendDate);
				string hResult = string.Empty;

				if (dateDiff.Days > 1)
					hResult = "> " + dateDiff.Days + " days ago";
				else if (dateDiff.Days == 1)
					hResult = "> " + dateDiff.Days + " day ago";
				else if (dateDiff.Hours > 1)
					hResult = "> " + dateDiff.Hours + " hrs ago";
				else if (dateDiff.Hours == 1)
					hResult = "> " + dateDiff.Hours + " hr ago";
				else if (dateDiff.Minutes > 1)
					hResult = dateDiff.Minutes + " mins ago";
				else if (dateDiff.Minutes <= 1)
					hResult = "1 min ago";
				return hResult;
			}
		}

		public string ExpiryDateGone
		{
			get
			{
				TimeSpan dateDiff = (DateTime.Now.ToUniversalTime() - ExpiryDate);
				string hResult = string.Empty;

				if (dateDiff.Days > 1)
					hResult = "> " + dateDiff.Days + " days ago";
				else if (dateDiff.Days == 1)
					hResult = "> " + dateDiff.Days + " day ago";
				else if (dateDiff.Hours > 1)
					hResult = "> " + dateDiff.Hours + " hrs ago";
				else if (dateDiff.Hours == 1)
					hResult = "> " + dateDiff.Hours + " hr ago";
				else if (dateDiff.Minutes > 1)
					hResult = dateDiff.Minutes + " mins ago";
				else if (dateDiff.Minutes <= 1)
					hResult = "1 min ago";
				return hResult;
			}
		}

		public string ToPublishDate
		{
			get
			{
				TimeSpan dateDiff = (FromDate - DateTime.Now.ToUniversalTime());
				string hResult = string.Empty;

				if (dateDiff.Days > 1)
					hResult = "> " + dateDiff.Days + " days";
				else if (dateDiff.Days == 1)
					hResult = "> " + dateDiff.Days + " day";
				else if (dateDiff.Hours > 1)
					hResult = dateDiff.Hours + " hrs";
				else if (dateDiff.Hours == 1)
					hResult = dateDiff.Hours + " hr";
				else if (dateDiff.Minutes > 1)
					hResult = dateDiff.Minutes + " mins";
				else if (dateDiff.Minutes <= 1)
					hResult = "1 min";
				return hResult;
			}
		}

		public int UserID { set; get; }

		public int TemplateType { set; get; }

		public int TreeID { set; get; } = -1;

		public string CCILREF { set; get; }

		public DateTime SendDate { set; get; } = Convert.ToDateTime("01/01/1753 00:00:00");

		public int MessageRevision { set; get; }

		public int InheritedFrom { set; get; }

		public int MessageStatus { set; get; }

		public int LockUserID { set; get; }

		public DateTime LockTimestamp { set; get; }

		public int JobID { set; get; } = 0;

		public int OriginalMessageID
		{
			get
			{
				if (string.IsNullOrWhiteSpace(IncidentRef))
					return 0;
				int messageIDPos = IncidentRef.Length - 7;
				return Convert.ToInt32(IncidentRef.Substring(messageIDPos, 7));
			}
		}

		public string LockUserName { set; get; }

		public string TOCName { set; get; }

		public string URL { set; get; }

		public bool IsDisabledTouch { set; get; }

		public bool ShowMap { set; get; }

		private string GetShortText(string TextToShorten, int FinalLength)
		{
			if (TextToShorten != null)
			{
				if (TextToShorten.Length <= FinalLength)
					return TextToShorten;
				int lastSpace = 0;
				for (int i = 0; i < FinalLength; i++)
				{
					if (TextToShorten.Substring(i, 1) == " ")
						lastSpace = i;
				}
				return TextToShorten.Substring(0, lastSpace);
			}
			else
			{
				return "";
			}
		}

		public string MediaID { set; get; }

		public string ImageFullPath { set; get; }

		public int NumberOfRecords { get; set; }

		public bool IsBSLMessage { get; set; }

		public bool? PreDefined { get; set; }

		public string TemplateBGColor { get; set; }

		public string MediaName { get; set; }

		public int? BslMessageID { set; get; }

		public string BGColor { set; get; }

		public bool BslMessageEdited { set; get; }
		public string CreatedUser { set; get; }
		public int? SecondsBetweenPages { get; set; }
		public int? OISTemplateEnum { get; set; }
		public string DateInfo { get; set; }
		public string IntroOverview { get; set; }
		public string WhatWeKnow { get; set; }
		public string ActionsTaken { get; set; }
		public string LocationName { get; set; }
		public string WhatYouCanDo { get; set; }
		public string Image0 { get; set; }
		public string Image1 { get; set; }
		public string Image2 { get; set; }
		public string Image3 { get; set; }
		public string Image4 { get; set; }
		public string Image5 { get; set; }
		public string ImageName0 { get; set; }
		public string ImageName1 { get; set; }
		public string ImageName2 { get; set; }
		public string ImageName3 { get; set; }
		public string ImageName4 { get; set; }
		public string ImageName5 { get; set; }
		public string StartDisruptionDate { get; set; }
		public string EndDisruptionDate { get; set; }

		public bool? IsCodeBlack { get; set; }

		public int? CodeBlackMessageID { get; set; }
	}
}
