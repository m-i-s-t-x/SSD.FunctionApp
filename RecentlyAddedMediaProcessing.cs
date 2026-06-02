using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.Extensions.Logging;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;
using ImageResizer;
using Newtonsoft.Json;
using SSD.FunctionApp.BL;
using SSD.FunctionApp.Factories;
using SSD.FunctionApp.Models;
using SSD.FunctionApp.Models.CodeBlack;
using Svg;
using System.Diagnostics;

namespace SSD.FunctionApp
{
    public static class RecentlyAddedMediaProcessing
    {
        private static ILogger _log = null;



        [FunctionName("DetectCodeBlackInFeeds")]
        public async static Task DetectCodeBlackInFeeds([TimerTrigger("%CodeBlackDetectScheduleTriggerTime%")] TimerInfo myTimer, ILogger log, ExecutionContext context)
        {
            log.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}##### Executing Azure Function '{context.FunctionName}' #####{Environment.NewLine}");
            log.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide '{context.FunctionName}' >>>{Environment.NewLine}Timer triggered @ {DateTime.Now}{Environment.NewLine}");
            log.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide '{context.FunctionName}' >>>{Environment.NewLine}Processing started >>>{Environment.NewLine}");

            if (myTimer.IsPastDue)
            {
                log.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide '{context.FunctionName}' >>>{Environment.NewLine}Timer is running late!!{Environment.NewLine}");
            }

            try
            {
                var detectCodeBlackRunner = new TenantCodeBlackManager(log);
                var tenantsToCheck = await detectCodeBlackRunner.GetTenantsWithTOCCodeAndFeedURLs();

                if (tenantsToCheck != null && tenantsToCheck.Any())
                {
                    log.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide '{context.FunctionName}' >>>{Environment.NewLine}Found {tenantsToCheck.Count} tenants to process{Environment.NewLine}");

                    var codeBlackProcessor = new CodeBlackProcessor(log);
                    await codeBlackProcessor.ProcessTenantFromCodeBlackMessages(detectCodeBlackRunner, tenantsToCheck);
                }
            }
            catch (Exception ex)
            {
                log.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside '{context.FunctionName}' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
        }

        #region Import player status data
        // Reference Link - https://docs.microsoft.com/en-us/azure/azure-functions/functions-bindings-timer?tabs=in-process&pivots=programming-language-csharp

        /// <summary>
        /// Get player list
        /// </summary>
        private static void GetPlayerList()
        {
            try
            {
                DataTable players = new DataTable();
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        using (var da = new SqlDataAdapter(cmd))
                        {
                            cmd.CommandType = CommandType.Text;
                            cmd.CommandText = "select IPAddress AS PlayersTableType from ClientSite where IsDeleted=0 and DataImportFlags != 0 and DataImportFlags IS NOT NULL";
                            conn.Open();
                            da.Fill(players);
                            if (players != null && players.Rows.Count > 0)
                            {
                                GetPlayerStatusData(players);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogError($"Error {ex.Message}, {ex.StackTrace}");
            }
        }

        private static void GetPlayerStatusData(DataTable players)
        {
            try
            {
                DataTable playerStatusDataTable = new DataTable();
                var connectionString = Environment.GetEnvironmentVariable("PlayerDataImportConnectionString");
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        using (var da = new SqlDataAdapter(cmd))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.CommandText = "GetPlayerDashboardStatsLatestFromListOfPlayers";
                            cmd.Parameters.AddWithValue("@players", players);
                            conn.Open();
                            da.Fill(playerStatusDataTable);
                        }
                    }
                }

                List<PlayerStatus> playerStatusData = new List<PlayerStatus>();

                _log.LogInformation($"Found {playerStatusDataTable.Rows.Count} players that might need processing");

                foreach (DataRow status in playerStatusDataTable.Rows)
                {
                    PlayerStatus item = new PlayerStatus();
                    item.id = string.IsNullOrWhiteSpace(status["id"].ToString()) ? null : new Nullable<int>(Convert.ToInt32(status["id"].ToString()));
                    item.deviceId = status["deviceId"].ToString();
                    item.dataReceivedTimestamp = string.IsNullOrWhiteSpace(status["dataReceivedTimestamp"].ToString()) ? null : new Nullable<DateTime>(Convert.ToDateTime(status["dataReceivedTimestamp"].ToString()).ToLocalTime());
                    item.measureTimestamp = string.IsNullOrWhiteSpace(status["measureTimestamp"].ToString()) ? null : new Nullable<DateTime>(Convert.ToDateTime(status["measureTimestamp"].ToString()).ToLocalTime());
                    item.criticalityState = string.IsNullOrWhiteSpace(status["criticalityState"].ToString()) ? null : new Nullable<int>(Convert.ToInt32(status["criticalityState"].ToString()));
                    item.measureId = string.IsNullOrWhiteSpace(status["measureId"].ToString()) ? null : new Nullable<int>(Convert.ToInt32(status["measureId"].ToString()));
                    item.measureValue = string.IsNullOrWhiteSpace(status["measureValue"].ToString()) ? null : new Nullable<decimal>(Convert.ToDecimal(status["measureValue"].ToString()));
                    item.dataMessageId = string.IsNullOrWhiteSpace(status["dataMessageId"].ToString()) ? null : new Nullable<int>(Convert.ToInt32(status["dataMessageId"].ToString()));
                    playerStatusData.Add(item);
                }

                DataTable Infromplayers = new DataTable();
                var connection = Environment.GetEnvironmentVariable("DBConnectionString");
                using (SqlConnection conn = new SqlConnection(connection))
                {
                    using (SqlCommand cmd = conn.CreateCommand())
                    {
                        using (var da = new SqlDataAdapter(cmd))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            cmd.CommandText = "GetAllListOfPlayers";
                            conn.Open();
                            da.Fill(Infromplayers);
                            _log.LogInformation($"We have {Infromplayers.Rows.Count} that need processing");
                            foreach (DataRow row in Infromplayers.Rows)
                            {
                                long siteID = Convert.ToInt32(row["SiteID"].ToString());
                                string player = row["IPAddress"].ToString();
                                int dataImportFlags = string.IsNullOrWhiteSpace(row["DataImportFlags"].ToString()) ? 0 : Convert.ToInt32(row["DataImportFlags"].ToString());

                                List<PlayerStatus> data = playerStatusData.Where(x => String.Equals(x.deviceId.Trim(), player.Trim(), StringComparison.CurrentCultureIgnoreCase)).Distinct().ToList();
                                if (data.Count > 0)
                                {
                                    _log.LogInformation($"About call ImportPlayerStatusInfo with {conn.Database} with DB server {conn.DataSource} to update player {row["IPAddress"]}, since we have a player");
                                    ImportPlayerStatusInfo(data, dataImportFlags, siteID); //INFM00107
                                }
                            }
                        }
                    }
                }

            }
            catch (Exception ex)
            {
                _log.LogError($"Error {ex.Message}, {ex.StackTrace}");
            }
        }

        private static void ImportPlayerStatusInfo(List<PlayerStatus> playerStatus, int dataImportFlags, long siteID)
        {
            /*
            flags sequence in DB for DataImportFlags
            1. Longitude = 2
            2. Latitude = 4
            3. BatteryVoltage = 8
            4. PlayerOISID = 16
            5. PlayerPublishID = 32
            6. StatusUpdated = 64
            7. UsedDiskSpace = 128
            8. DiskCapacity = 256
            9. BatteryVoltageRouterMeasured = 512
            */
            StringBuilder query = new StringBuilder();

            try
            {
                if (dataImportFlags != 0)
                {
                    Dictionary<string, List<int>> measuresProcessed = new Dictionary<string, List<int>>();
                    query = new StringBuilder();
                    query.Append("Update ClientSite SET ");
                    foreach (var row in playerStatus.OrderByDescending(x => x.dataReceivedTimestamp))
                    {
                        string comma = query.Length > 22 ? "," : "";
                        long? measureId = row.measureId;// Convert.ToInt64(row["measureId"].ToString());
                        decimal? measureValue = row.measureValue;// Convert.ToDecimal(row["measureValue"].ToString());
                        if (!measuresProcessed.ContainsKey(row.deviceId))
                        {
                            measuresProcessed.Add(row.deviceId, new List<int>());
                        }
                        switch (row.measureId)
                        {
                            case 8:
                                if ((8 & dataImportFlags) == 8)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(8))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with battary voltage {measureValue}.");
                                        query.Append(comma + "BatteryVoltage=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(8);
                                    }
                                }
                                break;
                            case 9:
                                if ((2 & dataImportFlags) == 2)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(9))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with longitude {measureValue}.");
                                        query.Append(comma + "Longitude=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(9);
                                    }
                                }
                                break;
                            case 10:
                                if ((4 & dataImportFlags) == 4)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(10))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with Latitude {measureValue}.");
                                        query.Append(comma + "Latitude=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(10);
                                    }
                                }
                                break;
                            case 11:
                                if ((256 & dataImportFlags) == 256)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(11))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with DiskCapacity {measureValue}.");
                                        query.Append(comma + "DiskCapacity=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(11);
                                    }
                                }
                                break;
                            case 12:
                                if ((128 & dataImportFlags) == 128)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(12))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with UsedDiskSpace {measureValue}.");
                                        query.Append(comma + "UsedDiskSpace=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(12);
                                    }
                                }
                                break;
                            case 44:
                                if ((512 & dataImportFlags) == 512)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(44))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with BatteryVoltageRouterMeasured {measureValue}.");
                                        query.Append(comma + "BatteryVoltageRouterMeasured=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(44);
                                    }
                                }
                                break;
                            case 52:
                                if ((32 & dataImportFlags) == 32)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(52))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with PlayerPublishID {measureValue}.");
                                        query.Append(comma + "PlayerPublishID=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(52);
                                    }
                                }
                                break;
                            case 53:
                                if ((16 & dataImportFlags) == 16)
                                {
                                    if (!measuresProcessed[row.deviceId].Contains(53))
                                    {
                                        _log.LogDebug($"Processing totem: {row.deviceId} with PlayerOISID {measureValue}.");
                                        query.Append(comma + "PlayerOISID=" + measureValue);
                                        measuresProcessed[row.deviceId].Add(53);
                                    }
                                }
                                break;
                            default:
                                break;
                        }
                    }
                    string commaStr = query.Length > 22 ? "," : "";
                    if ((64 & dataImportFlags) == 64 && playerStatus.Count > 0)
                    {
                        _log.LogDebug($"Processing totem: {playerStatus[0].deviceId} with date {Convert.ToDateTime(playerStatus.Max(r => r.dataReceivedTimestamp)).ToString("yyyy-MM-dd HH:mm:ss")}");
                        var statusUpdated = Convert.ToDateTime(playerStatus.Max(r => r.dataReceivedTimestamp)).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss");
                        query.Append(commaStr + "StatusUpdated=" + "'" + statusUpdated + "'");
                    }
                }

                if (query.Length > 22 || dataImportFlags == 0)
                {
                    string commaStr = query.Length > 22 ? "," : "";

                    #region Updating LocationUpdated column if LatLong exist in DB
                    if (playerStatus.Any(x => x.measureId == 9 || x.measureId == 10))
                    {
                        if (((2 & dataImportFlags) == 2) || ((4 & dataImportFlags) == 4))
                        {
                            _log.LogDebug($"Processing totem: {playerStatus[0].deviceId} with location date {Convert.ToDateTime(playerStatus.Max(r => r.dataReceivedTimestamp)).ToString("yyyy-MM-dd HH:mm:ss")}");
                            var list = playerStatus.Where(x => x.measureId == 9 || x.measureId == 10);
                            var locationUpdated = Convert.ToDateTime(list.Max(r => r.dataReceivedTimestamp)).ToString("yyyy-MM-dd HH:mm:ss");
                            query.Append(commaStr + "LocationUpdated=" + "'" + locationUpdated + "'");
                        }
                    }
                    #endregion

                    query.Append(" Where SiteId=" + siteID);
                    string script = query.ToString();
                    _log.LogDebug($"About to execurte SQL : {script}");

                    var conn = Environment.GetEnvironmentVariable("DBConnectionString");
                    using (SqlConnection connection = new SqlConnection(conn))
                    {
                        _log.LogInformation($"About to access DB {connection.Database} with DB server {connection.DataSource} to update player sql {script}");
                        connection.Open();
                        using (SqlCommand command = new SqlCommand(script, connection))
                        {
                            var rows = command.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _log.LogError($"Error {ex.Message}, {ex.StackTrace}");
            }
        }
        #endregion

        private static Media InitializeDefualts(CloudBlockBlob blob)
        {
            try
            {
                Media media = new Media()
                {
                    ApprovalStatus = 0,
                    DeleteStatus = 0,
                    Description = string.Empty,
                    FullFilename = string.Empty,
                    ShortPathname = string.Empty,
                    ShortFilename = string.Empty,
                    ThumbFullFilename = string.Empty,
                    PreviewFullFilename = string.Empty,
                    Filesize = string.Empty,
                    Notes = string.Empty,
                    Status = 1,
                    ClientID = 5,
                    Tags = string.Empty
                };
                media.Filesize = blob.Metadata["FileSize"];
                media.CompanyID = int.Parse(blob.Metadata["CompanyID"]);
                media.ShortFilename = blob.Metadata["FileName"];
                media.Description = media.ShortFilename;
                media.MediaType = int.Parse(blob.Metadata["MediaType"]);
                media.UserID = int.Parse(blob.Metadata["UserID"]);
                //media.ClientID = int.Parse(blob.Metadata["ClientID"]);
                media.FolderID = int.Parse(blob.Metadata["FolderID"]);
                media.ContentType = blob.Metadata["ContentType"];
                media.Id = blob.Metadata["Id"];
                if (blob.Metadata["ContentType"].Contains("video"))
                {
                    media.MediaInfo = blob.Metadata["MediaInfo"];
                    media.Duration = float.Parse(blob.Metadata["Duration"]);
                    media.FrameRate = Convert.ToInt32(double.Parse(blob.Metadata["FrameRate"]));
                    media.Height = int.Parse(blob.Metadata["Height"]);
                    media.Width = int.Parse(blob.Metadata["Width"]);
                }
                else if (blob.Metadata["ContentType"].Contains("audio"))
                {
                    media.Duration = float.Parse(blob.Metadata["Duration"]);
                    media.MediaInfo = blob.Metadata["MediaInfo"];
                }
                return media;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        #region Thumbnail

        private static async Task<Stream> CreateThumbnail(CloudBlockBlob blob, string sasToken, IDictionary<string, string> metaData, Media media)
        {
            try
            {
                if (blob != null)
                {
                    bool isSVG = blob.Metadata["ContentType"]?.Equals("image/svg+xml", StringComparison.OrdinalIgnoreCase) == true ||
                                 Path.GetExtension(blob.Name).Equals(".svg", StringComparison.OrdinalIgnoreCase);

                    MemoryStream ms = new MemoryStream(Int32.Parse(media.Filesize));

                    // If blob is image
                    if (blob.Metadata["ContentType"].Contains("image"))
                    {
                        await blob.DownloadToStreamAsync(ms);
                        ms.Position = 0;

                        if (isSVG)
                        {
                            // SVG – specify the generic type parameter
                            var svgDocument = global::Svg.SvgDocument.Open<global::Svg.SvgDocument>(ms);

                            // Get dimensions: fallback to viewBox if width/height missing
                            int width = (int)(svgDocument.Width.Value > 0 ? svgDocument.Width.Value : svgDocument.ViewBox.Width);
                            int height = (int)(svgDocument.Height.Value > 0 ? svgDocument.Height.Value : svgDocument.ViewBox.Height);
                            media.Width = width;
                            media.Height = height;
                            metaData["Width"] = width.ToString();
                            metaData["Height"] = height.ToString();

                            metaData["Orientation"] = height >= width ? "Portrait" : "Landscape";

                            // Thumbnail: 200px wide, proportional height
                            int thumbWidth = 200;
                            int thumbHeight = (int)((double)height / width * thumbWidth);
                            using (var thumbnailBitmap = svgDocument.Draw(thumbWidth, thumbHeight))
                            {
                                MemoryStream thumbStream = new MemoryStream();
                                thumbnailBitmap.Save(thumbStream, System.Drawing.Imaging.ImageFormat.Png);
                                thumbStream.Position = 0;
                                ms.Close();
                                return thumbStream;
                            }
                        }
                        else
                        {
                            Image image = Image.FromStream(ms);
                            media.Width = image.Width;
                            media.Height = image.Height;
                            metaData.Add("Width", image.Width.ToString());
                            metaData.Add("Height", image.Height.ToString());

                            if (image.Height >= image.Width)
                                metaData.Add("Orientation", "Portrait");
                            else
                                metaData.Add("Orientation", "Landscape");

                            ms.Seek(0, SeekOrigin.Begin);
                            MemoryStream thumbStream = new MemoryStream();
                            var instructions = new Instructions
                            {
                                Width = 200,
                                Mode = FitMode.Carve,
                                Scale = ScaleMode.Both
                            };
                            ImageBuilder.Current.Build(new ImageJob(ms, thumbStream, instructions));
                            ms.Close();
                            return thumbStream;
                        }
                    }
                    else if (blob.Metadata["ContentType"].Contains("audio") || blob.Metadata["ContentType"].Contains("application/x-shockwave-flash"))
                    {
                        // Audio or flash: just return the stream (no thumbnail)
                        return ms;
                    }
                    else
                    {
                        // Video: generate thumbnail via FFmpeg
                        return await GenerateVideoThumb(blob.Uri.ToString(), sasToken, metaData, int.Parse(media.Filesize));
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        /// <summary>
        /// Generates thumbnails for video
        /// </summary>
        /// <param name="videoStream"></param>
        /// <param name="sasToken"></param>
        /// <returns>thumbnail stream</returns>
        private static async Task<Stream> GenerateVideoThumb(string blobName, string sasToken, IDictionary<string, string> dictionary, int capicity)
        {
            try
            {
                MemoryStream ms = new MemoryStream
                {
                    Position = 0,
                    Capacity = capicity
                };
                var extension = (new FileInfo(dictionary["FileName"])).Extension.Split('.')[1];
                var thumbDuration = Environment.GetEnvironmentVariable("ThumbDuration");

                var ffMpeg = new NReco.VideoConverter.FFMpegConverter();
                ffMpeg.FFMpegToolPath = @"D:\home\data";

                NReco.VideoConverter.ConvertSettings set = new NReco.VideoConverter.ConvertSettings();
                set.MaxDuration = Convert.ToInt32(thumbDuration);
                set.SetVideoFrameSize(200, 200);
                ffMpeg.ConvertMedia(sasToken, extension, ms, NReco.VideoConverter.Format.gif, set);

                //Extracting path for azure function

                //ffMpeg.GetVideoThumbnail(sasToken, ms);
                ms.Position = 0;
                return ms;
            }

            catch (Exception ex)
            {
                _ = ex.Message;
            }
            return null;
        }

        private static async Task<Stream> ResizeImage(CloudBlockBlob blob, string sasToken, IDictionary<string, string> metaData, Media media)
        {
            try
            {
                if (blob != null)
                {
                    bool isSVG = blob.Metadata["ContentType"]?.Equals("image/svg+xml", StringComparison.OrdinalIgnoreCase) == true ||
                                 Path.GetExtension(blob.Name).Equals(".svg", StringComparison.OrdinalIgnoreCase);

                    MemoryStream ms = new MemoryStream(Int32.Parse(media.Filesize));

                    // If blob is image
                    if (blob.Metadata["ContentType"].Contains("image"))
                    {
                        int w = Convert.ToInt32(blob.Metadata["SetWidth"]);
                        int h = Convert.ToInt32(blob.Metadata["SetHeight"]);

                        await blob.DownloadToStreamAsync(ms);
                        ms.Position = 0;

                        if (isSVG)
                        {
                            // SVG – specify the generic type parameter
                            var svgDocument = global::Svg.SvgDocument.Open<global::Svg.SvgDocument>(ms);
                            using (var resizedBitmap = svgDocument.Draw(w, h))
                            {
                                MemoryStream resizedStream = new MemoryStream();
                                resizedBitmap.Save(resizedStream, System.Drawing.Imaging.ImageFormat.Png);
                                resizedStream.Position = 0;
                                ms.Close();

                                media.Width = w;
                                media.Height = h;
                                if (metaData.ContainsKey("Width")) metaData["Width"] = w.ToString();
                                if (metaData.ContainsKey("Height")) metaData["Height"] = h.ToString();

                                return resizedStream;
                            }
                        }
                        else
                        {
                            Image image = Image.FromStream(ms);
                            media.Width = w;
                            media.Height = h;
                            if (metaData.ContainsKey("Width")) metaData["Width"] = w.ToString();
                            if (metaData.ContainsKey("Height")) metaData["Height"] = h.ToString();

                            ms.Seek(0, SeekOrigin.Begin);
                            MemoryStream thumbStream = new MemoryStream();
                            var instructions = new Instructions
                            {
                                Width = w,
                                Height = h,
                                Mode = FitMode.Carve,
                                Scale = ScaleMode.Both
                            };
                            ImageBuilder.Current.Build(new ImageJob(ms, thumbStream, instructions));
                            ms.Close();
                            return thumbStream;
                        }
                    }
                }
                return null;
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        /// <summary>
        /// Uploads in blob and move the blob in their respective folder.
        /// </summary>
        /// <param name="thumbnail">Stream of thumbnail</param>
        /// <param name="containerName"></param>
        /// <param name="blobName"></param>
        /// <param name="extension"></param>
        private static async Task<bool> UploadToBlob(CloudBlockBlob blob, Stream thumbnail, Stream fullFile, Media media, string extension, IDictionary<string, string> metaData)
        {
            try
            {
                var conn = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
                CloudStorageAccount account = CloudStorageAccount.Parse(Environment.GetEnvironmentVariable("AzureWebJobsStorage"));
                CloudBlobClient blobClient = account.CreateCloudBlobClient();
                var containerName = GetContainerName(metaData["ComId"].ToString());

                CloudBlobContainer container = blobClient.GetContainerReference(containerName);
                container.CreateIfNotExists();
                if (thumbnail != null)
                {
                    thumbnail.Position = 0;
                }
                int resizeImageWidth = 0;
                int resizeImageHeight = 0;
                bool resizeImage = false;
                if (blob.Metadata["ContentType"].Contains("image") && metaData.Any(x => x.Key == "Resize") && blob.Metadata["Resize"] == "true")
                {
                    resizeImageWidth = Convert.ToInt32(blob.Metadata["SetWidth"]);
                    resizeImageHeight = Convert.ToInt32(blob.Metadata["SetHeight"]);
                    resizeImage = true;
                    if (fullFile != null)
                    {
                        fullFile.Position = 0;
                    }
                }


                CloudBlockBlob blobFullFile;
                CloudBlockBlob blobThumbnail;

                if (blob.Metadata.ContainsKey("FilePath"))
                {
                    var path = blob.Parent.Uri + blob.Metadata["FilePath"];
                    media.ThumbFullFilename = $"{path}{media.Id}_thumbnail.jpg";
                    media.PreviewFullFilename = $"{path}{media.Id}_thumbnail.jpg";
                    media.FullFilename = $"{path}Full File/{media.Id}{extension}";
                }
                else
                {
                    if ((blob.Metadata["ContentType"].Contains("video") || blob.Metadata["ContentType"].Contains("flash")) && thumbnail != null)
                    {
                        media.ThumbFullFilename = $"Recently Added/{media.Id}_thumbnail.gif";
                        media.PreviewFullFilename = $"Recently Added/{media.Id}_thumbnail.gif";
                        media.FullFilename = $"Recently Added/Full File/{media.Id}{extension}";
                    }
                    else
                    {
                        media.ThumbFullFilename = $"Recently Added/{media.Id}_thumbnail.jpg";
                        media.PreviewFullFilename = $"Recently Added/{media.Id}_thumbnail.jpg";
                        media.FullFilename = $"Recently Added/Full File/{media.Id}{extension}";
                    }
                }
                blobFullFile = container.GetBlockBlobReference(media.FullFilename);
                blobThumbnail = container.GetBlockBlobReference(media.ThumbFullFilename);

                foreach (var meta in metaData)
                {
                    blobFullFile.Metadata.Add(meta);
                    blobThumbnail.Metadata.Add(meta);
                }
                if (blob.Metadata["ContentType"].Contains("image") && !resizeImage)
                {
                    media.Width = int.Parse(blobThumbnail.Metadata["Width"]);
                    media.Height = int.Parse(blobThumbnail.Metadata["Height"]);
                    media.Duration = 10;
                }

                if (blob.Metadata["ContentType"].Contains("map") || blob.Metadata["ContentType"].Contains("text/plain"))
                {
                    media.Duration = 10;
                }

                if (blob.Metadata["ContentType"].Contains("pdf"))
                {
                    media.Duration = 10;
                }
                blobFullFile.Properties.ContentType = blob.Metadata["ContentType"];
                if ((blob.Metadata["ContentType"].Contains("video") || blob.Metadata["ContentType"].Contains("flash")) && thumbnail != null)
                {
                    blobThumbnail.Properties.ContentType = "image/gif";
                }
                else
                {
                    blobThumbnail.Properties.ContentType = "image/jpeg";
                }

                await blobFullFile.UploadFromStreamAsync(fullFile);
                if (thumbnail == null)
                {
                    var thumbRefrence = blob.Container.GetBlockBlobReference("nothumb.png");
                    await blobThumbnail.StartCopyAsync(thumbRefrence);
                }
                else
                {
                    await blobThumbnail.UploadFromStreamAsync(thumbnail);
                }
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private static string GetContainerName(string v)
        {
            try
            {
                int companyID = 0;
                int.TryParse(v, out companyID);
                if (companyID > 0 && companyID < 10)
                {
                    return $"00{companyID}";
                }
                else if (companyID > 10 && companyID < 99)
                {
                    return $"0{companyID}";
                }
                else
                {
                    return $"{companyID}";
                }
            }
            catch (Exception ex)
            {

                throw;
            }
        }
    
        #endregion

        private static void AddDBErrorRecord(CloudBlockBlob blob, string message, string messageType)
        {
            var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                connection.Open();
                //updating the bsl message table if we are getting ois message id in blob meta data
                if (Int32.Parse(blob.Metadata["OISMessageId"]) != 0)
                {
                    var bslMessagesQuery3 = $@"UPDATE [dbo].[BSLMessages]
                                       SET [LastModificationTime] = '{ConvertDateTimeToString(DateTime.UtcNow.ToUniversalTime())}'
                                          ,[MessageType] = '{messageType.ToString()}'
                                          ,[Message] = '{message.ToString()}'
                                     WHERE OISMessageId ={Int32.Parse(blob.Metadata["OISMessageId"])}";
                    using (SqlCommand command = new SqlCommand(bslMessagesQuery3, connection))
                    {
                        var rows = command.ExecuteNonQuery();
                    }
                }
            }
        }

        private static void AddDBRecord(CloudBlockBlob blob, Media media, int tenantId, int userId, string message, string messageType, ILogger logger)
        {
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");

                if (!string.IsNullOrWhiteSpace(media.FullFilename) && !string.IsNullOrWhiteSpace(media.ThumbFullFilename) && !string.IsNullOrWhiteSpace(media.PreviewFullFilename))
                {
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        string query;
                        var ValidFrom = DateTime.Now.Date.ToShortDateString();
                        var ValidTo = DateTime.Now.AddYears(1).Date.ToShortDateString();
                        media.MediaModifedDate = DateTime.UtcNow.ToUniversalTime();
                        media.ValidFrom = DateTime.UtcNow.ToUniversalTime();
                        media.ValidTo = DateTime.UtcNow.AddYears(1).Date;
                        media.LastUsedDate = DateTime.UtcNow.ToUniversalTime();
                        media.MediaAccessedDate = DateTime.UtcNow.ToUniversalTime();
                        media.MediaCreationDate = DateTime.UtcNow.ToUniversalTime();
                        media.AddedToSystemDate = DateTime.UtcNow.ToUniversalTime();
                        media.DeletionDate = DateTime.UtcNow.Date.AddYears(10).Date;

                        //TODO - Needs to set orientation for videos
                        query = $@"INSERT INTO Medias(
                                    ShortFilename, MediaType, AddedToSystemDate,DeletionDate,
                                    CompanyID, DeleteStatus, ApprovalStatus, 
                                    ClientID, Description, Duration,
                                    Filesize, FolderID, FrameCount, 
                                    FrameRate, FullFilename, Height, 
                                    IsProfiled, LastUsedDate, MediaAccessedDate,
                                    MediaCreationDate,MediaInfo,MediaModifedDate,
                                    Notes, OverrideDuration, PreviewFullFilename,
                                    ShortPathname, Status, Tags, 
                                    ThumbFullFilename, UserID, Visibility,
                                    VolumeLevel, Width, ValidFrom, ValidTo, MediaNeverExpire) 
                            VALUES('{media.ShortFilename.Replace("'", "''")}','{media.MediaType}','{ConvertDateTimeToString(media.AddedToSystemDate)}', '{ConvertDateTimeToString(media.DeletionDate)}',
                                   '{media.CompanyID}','{media.DeleteStatus}','{media.ApprovalStatus}',
                                   '{media.ClientID}', '{media.Description.Replace("'", "''")}','{media.Duration}',
                                   '{media.Filesize}','{media.FolderID}','{media.FrameCount}',
                                   '{media.FrameRate}','{media.FullFilename}','{media.Height}',
                                   '{media.IsProfiled}','{ConvertDateTimeToString(media.LastUsedDate)}','{ConvertDateTimeToString(media.MediaAccessedDate)}','{ConvertDateTimeToString(media.MediaCreationDate)}','{media.MediaInfo}','{ConvertDateTimeToString(media.MediaModifedDate)}',
                                   '{media.Notes}','{media.OverrideDuration}','{media.PreviewFullFilename}',
                                   '{media.ShortPathname}','{media.Status}','{media.Tags}',
                                   '{media.ThumbFullFilename}','{media.UserID}','{media.Visibility}',
                                   '{media.VolumeLevel}','{media.Width}','{ConvertDateTimeToString(media.ValidFrom)}','{ConvertDateTimeToString(media.ValidTo)}','{true}');";
                        string identity = "Select @@Identity";
                        using (SqlCommand command = new SqlCommand(query, connection))
                        {
                            command.Parameters.Add("@MediaID", SqlDbType.Int).Direction = ParameterDirection.Output;
                            var rows = command.ExecuteNonQuery();
                            command.CommandText = identity;
                            media.MediaID = Convert.ToInt32(command.ExecuteScalar().ToString());
                        }

                        var mediaAuditLogQuery = $@"
                                                INSERT INTO [dbo].[MediaAuditLogs]
                                                           (
                                                           [Event]
                                                           ,[Notes]
                                                           ,[MediaID]
                                                           ,[LastModification]
                                                           ,[TenantId])
                                                     VALUES
                                                           (
                                                           'Upload'
                                                           ,'{null}'
                                                           ,'{media.MediaID}'
                                                           ,GETUTCDATE()
                                                           ,'{media.CompanyID}')";
                        using (SqlCommand command = new SqlCommand(mediaAuditLogQuery, connection))
                        {
                            var rows = command.ExecuteNonQuery();
                        }

                        var query1 = $@"INSERT INTO AbpNotificationSubscriptions
                       (Id,
                        CreationTime
                       ,CreatorUserId
                       ,EntityId
                       ,EntityTypeAssemblyQualifiedName
                       ,EntityTypeName
                       ,NotificationName
                       ,TenantId
                       ,UserId)
                 VALUES
                       ('{Guid.NewGuid()}'
                        ,'{ConvertDateTimeToString(DateTime.UtcNow)}'
                       ,'{null}'
                       ,'{null}'
                       ,'{null}'
                       ,'{null}'
                       ,'App.NewMediaUpload'
                       ,'{tenantId}'
                       ,'{userId}')";

                        using (SqlCommand command = new SqlCommand(query1, connection))
                        {
                            var rows = command.ExecuteNonQuery();
                        }


                        //Creating media info from metadata and insert the recoard in table MediaMetaDataInfo 
                        var medadata = "MediaType :" + media.MediaType + " " +
                            "FolderID :" + media.FolderID + " " +
                            "CompanyID :" + media.CompanyID + " " +
                            "UserID :" + media.UserID + " " +
                            "Id :" + media.Id + " " +
                            "FileSize :" + media.Filesize + " " +
                            "MediaId :" + media.MediaID + " " +
                            "ContentType :" + media.ContentType + " " +
                            "FileName :" + media.ShortFilename + " " +
                            "Width :" + media.Width + " " +
                            "Height :" + media.Height + " " +
                            "Orientation :" + (media.Height >= media.Width ? "Portrait" : "Landscape");

                        var query2 = $@"INSERT INTO [dbo].[MediaMetaDataInfo]
                                   ([CreationTime]
                                   ,[CreatorUserId]
                                   ,[LastModificationTime]
                                   ,[LastModifierUserId]
                                   ,[IsDeleted]
                                   ,[DeleterUserId]
                                   ,[DeletionTime]
                                   ,[MediaId]
                                   ,[Metadata])
                             VALUES
                                   ('{ConvertDateTimeToString(media.MediaModifedDate)}'
                                   ,'{media.UserID}'
                                   ,'{ConvertDateTimeToString(media.MediaModifedDate)}'
                                   ,'{media.UserID}'
                                   ,'0'
                                   ,''
                                   ,'{ConvertDateTimeToString(media.MediaModifedDate)}'
                                   ,'{media.MediaID}'
                                   ,'{medadata}')";

                        using (SqlCommand command = new SqlCommand(query2, connection))
                        {
                            var rows = command.ExecuteNonQuery();
                        }

                        //updating the bsl message table if we are getting ois message id in blob meta data
                        if (Int32.Parse(blob.Metadata["OISMessageId"]) != 0)
                        {
                            var query3 = $@"UPDATE [dbo].[BSLMessages]
                                       SET [LastModificationTime] = '{ConvertDateTimeToString(media.MediaModifedDate)}'
                                          ,[LastModifierUserId] = {media.UserID}
                                          ,[MediaId] = {media.MediaID}
                                          ,[MessageType] = '{messageType.ToString()}'
                                          ,[Message] = '{message.ToString()}'
                                     WHERE OISMessageId ={Int32.Parse(blob.Metadata["OISMessageId"])}";
                            using (SqlCommand command = new SqlCommand(query3, connection))
                            {
                                var rows = command.ExecuteNonQuery();
                            }

                            var query4 = $@"UPDATE [dbo].[OISSavedMessages]
                                       SET [LastModificationTime] = '{ConvertDateTimeToString(media.MediaModifedDate)}'
                                          ,[LastModifierUserId] = {media.UserID}
                                          ,[MediaId] = {media.MediaID}
                                          ,[BslMessageID] = {Int32.Parse(blob.Metadata["BSLMessageId"])}
                                          ,[ImageFullPath] ='{media.FullFilename}'
                                     WHERE Id ={Int32.Parse(blob.Metadata["OISMessageId"])}";
                            using (SqlCommand command = new SqlCommand(query4, connection))
                            {
                                var rows = command.ExecuteNonQuery();
                            }
                        }

                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Error writing new media to db because {ex}");
            }
        }

        private static void SetNumericSuffix(List<IListBlobItem> blobs, Media media, string fileName, string loginCompanyId, CloudBlockBlob cloudBlob, IDictionary<string, string> metaData)
        {
            var name = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            var length = name.Length;
            bool hasSuffix = true;
            if (name[length - 1] == ')')
            {
                int i = length - 1;
                try
                {
                    while (true)
                    {
                        if (name[i] != '(')
                        {
                            if ((name[i] != '(') && (name[i] != ')'))
                            {
                                var num = int.Parse(name[i].ToString());
                            }
                            name = name.Remove(i, 1);
                            i--;
                        }
                        else
                        {
                            name = name.Remove(i, 1);
                            break;
                        }
                    }
                }
                catch (Exception e)
                {
                    var error = e.Message;
                    hasSuffix = false;
                }
            }
            else
            {
                hasSuffix = false;
            }
            var conn = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
            CloudStorageAccount account = CloudStorageAccount.Parse(Environment.GetEnvironmentVariable("AzureWebJobsStorage"));
            CloudBlobClient blobClient = account.CreateCloudBlobClient();
            loginCompanyId = GetContainerName(loginCompanyId);
            CloudBlobContainer container = blobClient.GetContainerReference(loginCompanyId);

            if (!hasSuffix)
            {
                name = fileName;
            }
            metaData["OriginalFileName"] = name + extension;
            int index = 0;
            if (cloudBlob.Metadata.ContainsKey("FilePath"))
            {
                var file = container.GetBlockBlobReference($"{cloudBlob.Metadata["FilePath"]}{name}{extension}.txt");
                if (file.Exists())
                {
                    int.TryParse(file.Metadata["Index"], out index);
                    metaData["FileName"] = $"{name}({index}){Path.GetExtension(fileName)}";
                    file.Metadata["Index"] = (index + 1).ToString();


                }
                else
                {
                    file.Metadata["Index"] = "1";
                    metaData["FileName"] = $"{name}{Path.GetExtension(fileName)}";
                    foreach (var meta in metaData)
                    {
                        file.Metadata.Add(meta);
                    }
                    file.UploadText("");
                }
            }
            else
            {
                var file = container.GetBlockBlobReference($"Recently Added/{media.Id}{extension}.txt");
                if (file.Exists())
                {
                    int.TryParse(file.Metadata["Index"], out index);
                    metaData["FileName"] = $"{name}({index}){Path.GetExtension(fileName)}";
                    file.Metadata["Index"] = (index + 1).ToString();
                }
                else
                {
                    file.Metadata["Index"] = "0";
                    foreach (var meta in metaData)
                    {
                        file.Metadata.Add(meta);
                    }
                    metaData["FileName"] = $"{name}{Path.GetExtension(fileName)}";
                    file.UploadText("");
                }
            }
        }


        private static string ConvertDateTimeToString(DateTime date)
        {
            return date.ToString("yyyy-MM-dd HH:mm:ss");
        }

        private static async void NotificationToResizeImage(int tenantId, int userId, CloudBlockBlob blob)
        {
            var baseURL = Environment.GetEnvironmentVariable("APIUrl");

#if DEBUG
            baseURL = "https://localhost:44300";
#endif
            var imageName = blob.Metadata["FileName"];
            var endpoint = @"/api/services/app/Chat/GetSendResizeMessage?TenantId=" + tenantId + "&UserId=" + userId + "&imageName=" + imageName;

            using (var httpClient = new HttpClient())
            {
                using (var request = new HttpRequestMessage(new HttpMethod("GET"), baseURL + endpoint))
                {
                    request.Headers.TryAddWithoutValidation("Accept", "application/json");
                    request.Headers.TryAddWithoutValidation("Authorization", blob.Metadata["Authorization"]);
                    var response = await httpClient.SendAsync(request);
                }
            }
        }
    }
}