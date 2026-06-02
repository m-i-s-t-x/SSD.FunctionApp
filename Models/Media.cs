using System;

namespace SSD.FunctionApp.Models
{
    public class Media
    {
        public string Id { get; set; }
        public int MediaID { get; set; }
        public int CompanyID { get; set; }
        public int ClientID { get; set; }
        public int UserID { get; set; }
        public string Description { get; set; }
        public int MediaType { get; set; }
        public string FullFilename { get; set; }
        public string ShortPathname { get; set; }
        public string ShortFilename { get; set; }
        public string ThumbFullFilename { get; set; }
        public string PreviewFullFilename { get; set; }
        public string Filesize { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public string Tags { get; set; }
        public DateTime MediaCreationDate { get; set; }
        public DateTime MediaModifedDate { get; set; }
        public DateTime MediaAccessedDate { get; set; }
        public DateTime AddedToSystemDate { get; set; }
        public DateTime LastUsedDate { get; set; }
        public float VolumeLevel { get; set; }
        public string MediaInfo { get; set; }
        public int Status { get; set; }
        public int FrameRate { get; set; }
        public int FrameCount { get; set; }
        public float Duration { get; set; }
        public int ApprovalStatus { get; set; }
        public int DeleteStatus { get; set; }
        public DateTime DeletionDate { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public int FolderID { get; set; }
        public string Notes { get; set; }
        public float OverrideDuration { get; set; }
        public bool IsProfiled { get; set; }
        public bool Visibility { get; set; }
        public string ContentType { get; set; }
    }
}
