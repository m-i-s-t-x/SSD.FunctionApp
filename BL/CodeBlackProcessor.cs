using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Dynamic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Dapper;
using Newtonsoft.Json;
using SSD.FunctionApp.Factories;
using SSD.FunctionApp.Models.Abp.Response;
using SSD.FunctionApp.Models.API.Response.DTO;
using SSD.FunctionApp.Models.CodeBlack;
using SSD.FunctionApp.Models.CodeBlack.DTO;
using SSD.FunctionApp.Models.CodeBlack.Request.DTO;
using SSD.FunctionApp.Models.CodeBlack.Response.DTO;
using SSD.FunctionApp.Models.Feed.DTO;
using SSD.FunctionApp.Models.TenantUser.Response.DTO;

namespace SSD.FunctionApp.BL
{
    public class CodeBlackProcessor
    {
        private readonly string API_URL = Environment.GetEnvironmentVariable("APIUrl", EnvironmentVariableTarget.Process);
        private readonly string DB_CONNECTION_STRING = Environment.GetEnvironmentVariable("DBConnectionString", EnvironmentVariableTarget.Process);
        private readonly string CODE_BLACK_USERNAME = Environment.GetEnvironmentVariable("CodeBlackUserName", EnvironmentVariableTarget.Process);
        private readonly string CODE_BLACK_PASSWORD = Environment.GetEnvironmentVariable("CodeBlackPassword", EnvironmentVariableTarget.Process);
        private readonly string CODE_BLACK_OIS_GROUP_NAME = Environment.GetEnvironmentVariable("CodeBlackOISGroupName", EnvironmentVariableTarget.Process);
        private readonly string SAVED_MESSAGE_TAG = Environment.GetEnvironmentVariable("SavedMessageTag", EnvironmentVariableTarget.Process);

        private ILogger _logger;

        public CodeBlackProcessor(ILogger logger)
        {
            _logger = logger;
        }

        public async Task<SavedMessageResponse> GetFavoriteMessage(string messageTag, int tenantID, long userID)
        {
            SavedMessageResponse savedMessageResponse = null;
            try
            {
                var dynamicParameters = new DynamicParameters();
                dynamicParameters.Add("@PageSize", 1000);
                dynamicParameters.Add("@PageIndex", 1);
                dynamicParameters.Add("@UserID", userID);
                dynamicParameters.Add("@MessageType", 3);
                dynamicParameters.Add("@CompanyID", tenantID);

                using (IDbConnection conn = new SqlConnection(DB_CONNECTION_STRING))
                {
                    var results = await conn.QueryAsync<SavedMessageResponse>("dbo.GetFavouriteMessage", dynamicParameters, commandType: CommandType.StoredProcedure);
                    savedMessageResponse = results.FirstOrDefault(x => x.messageTag == messageTag);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetFavoriteMessage' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return savedMessageResponse;
        }

        public async Task<List<GroupInfo>> GetMessageTotems(int tenantID)
        {
            var group = new List<GroupInfo>();
            try
            {
                using (IDbConnection conn = new SqlConnection(DB_CONNECTION_STRING))
                {
                    var parameters = new { TenantID = tenantID, CodeBlackOISGroupName = CODE_BLACK_OIS_GROUP_NAME };
                    string query = @"SELECT g.TreeID, g.id AS LocationID, g.Caption AS MachineName 
                                   FROM GroupHeader gh 
                                   JOIN GroupNodes g ON gh.GroupID = g.TreeID 
                                   WHERE gh.TenantId = @TenantID 
                                   AND gh.GroupTitle = @CodeBlackOISGroupName 
                                   AND g.Parent IS NOT NULL 
                                   AND gh.IsDeleted = 0 
                                   AND g.IsDeleted = 0";

                    var records = await conn.QueryAsync<GroupInfo>(query, parameters);
                    group.AddRange(records);

                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'GetMessageTotems' >>>{Environment.NewLine}Found {group.Count} message totems{Environment.NewLine}tenantID: {tenantID}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetMessageTotems' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return group;
        }

        public async Task<bool> ExpireOISMessage(long userId, int tenantId, string accessToken)
        {
            bool result = false;

            try
            {
                List<int> messageIdsToExpire = new List<int>();

                using (IDbConnection conn = new SqlConnection(DB_CONNECTION_STRING))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@userid", userId);
                    parameters.Add("@savedMessageTag", SAVED_MESSAGE_TAG);

                    string query = @"SELECT id FROM OISSavedMessages 
                           WHERE UserID = @userid 
                           AND IsCodeBlack = 1 
                           AND MessageTag <> @savedMessageTag 
                           AND ExpiryDate > GETUTCDATE() 
                           AND IsDeleted = 0 
                           ORDER BY CreationTime DESC";

                    var ids = await conn.QueryAsync<int>(query, parameters);
                    messageIdsToExpire.AddRange(ids);

                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}Found {messageIdsToExpire.Count} active Code Black {(messageIdsToExpire.Count != 1 ? "messages" : "message")} to expire{Environment.NewLine}userID: {userId}{Environment.NewLine}");
                }

                if (messageIdsToExpire.Count == 0)
                {
                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}No active Code Black messages found to expire{Environment.NewLine}");
                    return true;
                }

                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                    client.Timeout = TimeSpan.FromSeconds(30);

                    foreach (var currentMessageId in messageIdsToExpire)
                    {
                        try
                        {
                            _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}Expiring messageID: {currentMessageId}{Environment.NewLine}");
                            HttpResponseMessage response = await client.PostAsJsonAsync($"{API_URL}/api/services/app/OISMessage/ExpiredMessage?messageID={currentMessageId}&manualExpire=true", "");

                            if (response.IsSuccessStatusCode)
                            {
                                string responseBody = await response.Content.ReadAsStringAsync();
                                var reponseAsJson = JsonConvert.DeserializeObject<Models.CodeBlack.WEBAPIResponse.Root>(responseBody);

                                if (reponseAsJson?.result?.response != null)
                                {
                                    string responseAsJSON = JsonConvert.SerializeObject(reponseAsJson.result.response);
                                    var savedMessageResponse = JsonConvert.DeserializeObject<SavedMessageResponse>(responseAsJSON);

                                    result = await SubmitToPlayer(savedMessageResponse.id, accessToken);

                                    if (result)
                                    {
                                        _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}Successfully expired and submitted to player{Environment.NewLine}messageID: {currentMessageId}{Environment.NewLine}");
                                    }
                                    else
                                    {
                                        _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}Failed to submit expired to player{Environment.NewLine}messageID: {currentMessageId}{Environment.NewLine}");
                                        return false;
                                    }
                                }
                                else
                                {
                                    _logger.LogWarning($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}Unexpected API response format{Environment.NewLine}messageID: {currentMessageId}{Environment.NewLine}");
                                }
                            }
                            else
                            {
                                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ExpireOISMessage' >>>{Environment.NewLine}API call to expire failed{Environment.NewLine}messageID: {currentMessageId}{Environment.NewLine}status: {response.StatusCode}{Environment.NewLine}");
                                return false;
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'ExpireOISMessage' >>>{Environment.NewLine}messageID: {currentMessageId}{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                            return false;
                        }
                    }
                }
                result = true;
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'ExpireOISMessage' >>>{Environment.NewLine}Unable to expire message{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return result;
        }

        public async Task<SavedMessageResponse> SaveMessage(SavedMessageRequest message, string accessToken)
        {
            SavedMessageResponse savedMessageResponse = null;

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                    client.Timeout = TimeSpan.FromSeconds(30);

                    HttpResponseMessage response = await client.PostAsJsonAsync($"{API_URL}/api/services/app/OISMessage/SavedMessages", message);
                    response.EnsureSuccessStatusCode();

                    string responseBody = await response.Content.ReadAsStringAsync();
                    var reponseAsJson = JsonConvert.DeserializeObject<Models.CodeBlack.WEBAPIResponse.Root>(responseBody);

                    if (reponseAsJson?.result?.response != null)
                    {
                        string responseAsJSON = JsonConvert.SerializeObject(reponseAsJson.result.response);
                        savedMessageResponse = JsonConvert.DeserializeObject<SavedMessageResponse>(responseAsJSON);
                        _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'SaveMessage' >>>{Environment.NewLine}Successfully saved{Environment.NewLine}messageID: {savedMessageResponse.id}{Environment.NewLine}");
                    }
                    else
                    {
                        _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'SaveMessage' >>>{Environment.NewLine}Unexpected response format from SaveMessage API{Environment.NewLine}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'SaveMessage' >>>{Environment.NewLine}Unable to save message{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return savedMessageResponse;
        }

        public async Task<bool> SubmitToPlayer(int messageId, string accessToken)
        {
            bool result = false;

            try
            {
                using (HttpClient client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                    client.Timeout = TimeSpan.FromSeconds(30);

                    HttpResponseMessage response = await client.PostAsJsonAsync($"{API_URL}/api/services/app/OISMessage/SubmitMessageToPlayer?DeletedPlayers=&messageID={messageId}", "");

                    string responseBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        try
                        {
                            var responseObject = JsonConvert.DeserializeObject<dynamic>(responseBody);

                            // Success checks
                            bool hasExplicitSuccess = responseObject.success == true || responseObject.result == true;
                            bool hasNoExplicitFailure = responseObject.success != false && responseObject.result != false;
                            bool hasNoError = responseObject.error == null;
                            bool isAuthorized = responseObject.unAuthorizedRequest != true;

                            // Consider it successful only if:
                            // 1. We have explicit success indicators OR no explicit failure with no errors
                            // 2. AND no errors present
                            // 3. AND request is authorized
                            bool success = (hasExplicitSuccess || (hasNoExplicitFailure && hasNoError))
                                           && hasNoError
                                           && isAuthorized;

                            result = success;

                            if (success)
                            {
                                _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'SubmitToPlayer' >>>{Environment.NewLine}Completed successfully!{Environment.NewLine}messageID: {messageId}{Environment.NewLine}");
                            }
                            else
                            {
                                var reasons = new List<string>();
                                if (responseObject.success == false) reasons.Add("success=false");
                                if (responseObject.result == false) reasons.Add("result=false");
                                if (responseObject.error != null) reasons.Add($"error={responseObject.error}");
                                if (responseObject.unAuthorizedRequest == true) reasons.Add("unauthorized");

                                _logger.LogWarning($@"{Environment.NewLine}[Code Black]{Environment.NewLine}SubmitToPlayer for message: {messageId} failed.
                                    Reasons: {string.Join(Environment.NewLine + "  - ", reasons)}
                                    HTTP Status: {response.StatusCode}
                                    Full Response: {responseBody}{Environment.NewLine}");
                            }
                        }
                        catch (JsonException jsonEx)
                        {
                            _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'SubmitToPlayer' >>>{Environment.NewLine}Failed to parse JSON response{Environment.NewLine}messageID: {messageId}{Environment.NewLine}Response: {responseBody}{Environment.NewLine}Error: {jsonEx.Message}{Environment.NewLine}");
                            result = false;
                        }
                    }
                    else
                    {
                        _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'SubmitToPlayer' >>>{Environment.NewLine}API call failed{Environment.NewLine}messageID: {messageId}{Environment.NewLine}Status: {response.StatusCode}{Environment.NewLine}Response: {responseBody}{Environment.NewLine}");
                        result = false;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'SubmitToPlayer' >>>{Environment.NewLine}Unable to submit to player{Environment.NewLine}messageID: {messageId}{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                result = false;
            }

            return result;
        }

        public async Task<int> CreateMessage(int? templateID, List<GroupInfo> groupInfo, CodeBlackFeedDetailsDTO codeBlackFeedDetails, int codeBlackMessageID, string accessToken)
        {
            if (!templateID.HasValue)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Cannot create message{Environment.NewLine}templateID is null{Environment.NewLine}");
                return -1;
            }

            if (groupInfo == null || groupInfo.Count == 0)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Cannot create message{Environment.NewLine}No group info available{Environment.NewLine}");
                return -1;
            }

            try
            {
                var locationIds = groupInfo.Select(x => x.LocationID).ToList();
                var totems = groupInfo.Select(x => x.MachineName).ToList();

                int templateid = templateID.Value;
                int treeid = groupInfo[0].TreeId;

                SavedMessageRequest savedMessageRequest = SavedMessageFactory.CreateSavedMessage(
                    codeBlackFeedDetails.Summary,
                    codeBlackFeedDetails.DisruptionDetail,
                    codeBlackMessageID,
                    locationIds,
                    totems,
                    templateid,
                    treeid);

                var messageResult = await SaveMessage(savedMessageRequest, accessToken);

                if (messageResult != null && messageResult.id > 0)
                {
                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Submitting to player{Environment.NewLine}messageID: {messageResult.id}{Environment.NewLine}");
                    bool submitResult = await SubmitToPlayer(messageResult.id, accessToken);

                    if (submitResult)
                    {
                        _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Successfully created and submitted!{Environment.NewLine}messageID: {messageResult.id}{Environment.NewLine}");
                        return messageResult.id;
                    }
                    else
                    {
                        _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Failed to submit to player{Environment.NewLine}messageID: {messageResult.id}{Environment.NewLine}");
                        return -1;
                    }
                }
                else
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateMessage' >>>{Environment.NewLine}Failed to save message{Environment.NewLine}No valid messageID returned{Environment.NewLine}");
                    return -1;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'CreateMessage' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                return -1;
            }
        }

        public async Task ProcessTenantFromCodeBlackMessages(TenantCodeBlackManager detectCodeBlackRunner, List<CodeBlackTenant> currentTenants)
        {
            _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'ProcessTenantFromCodeBlackMessages' >>>{Environment.NewLine}Now processing {currentTenants.Count} tenants in parallel{Environment.NewLine}");

            var tenantIds = currentTenants.Select(t => t.ID).ToList();
            var tenantNames = currentTenants.Select(t => t.TenantName).ToList();

            var tenantUsers = await GetTenantUsersByTenantIds(CODE_BLACK_USERNAME, tenantIds);
            // var tenantUsers = await GetTenantUsersByTenantNames(CODE_BLACK_USERNAME, tenantNames);

            var codeBlackMessagesAnalysis = await AnalyzeCodeBlackMessagesByTenantIds(tenantIds);

            // Create lookup dictionaries for efficient access
            var tenantLookup = currentTenants.ToDictionary(t => t.ID, t => t);
            var userLookup = tenantUsers.Where(u => u.IsSuccess).ToDictionary(u => u.TenantId, u => u);

            // Process tenants that need Code Black messages created
            var createMessageTasks = new List<Task>();
            foreach (var tenantEntry in codeBlackMessagesAnalysis.IsCodeBlackAndIsNotTracked)
            {
                var tenantId = tenantEntry.Key;

                if (tenantLookup.TryGetValue(tenantId, out var tenant) &&
                    userLookup.TryGetValue(tenantId, out var user))
                {
                    createMessageTasks.Add(InitializeProcessCodeBlackCreation(tenant, tenantEntry.Value, user, detectCodeBlackRunner));
                }
                else
                {
                    _logger.LogWarning($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Missing tenant or user for Code Black creation{Environment.NewLine}tenantID: {tenantId}{Environment.NewLine}");
                }
            }

            // Process tenants that need messages expired
            var expireMessageTasks = new List<Task>();
            foreach (var tenantEntry in codeBlackMessagesAnalysis.IsNotCodeBlackAndIsTracked)
            {
                var tenantId = tenantEntry.Key;

                if (tenantLookup.TryGetValue(tenantId, out var tenant) &&
                    userLookup.TryGetValue(tenantId, out var user))
                {
                    expireMessageTasks.Add(InitializeProcessCodeBlackExpiration(tenant, user));
                }
                else
                {
                    _logger.LogWarning($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Missing tenant or user for Code Black expiration{Environment.NewLine}tenantID: {tenantId}{Environment.NewLine}");
                }
            }

            // Execute all tasks in parallel with limited concurrency
            var allTasks = createMessageTasks.Concat(expireMessageTasks);
            await ExecuteWithConcurrencyLimit(allTasks, maxConcurrency: 5);

            _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Completed parallel processing{Environment.NewLine}Created: {createMessageTasks.Count} messages{Environment.NewLine}Expired: {expireMessageTasks.Count} messages{Environment.NewLine}");
        }

        public async Task CreateNewMessage(CodeBlackTenant currentTenant, CodeBlackFeedDetailsDTO codeBlackFeedDetails, CodeBlackMessagesIssuedTracker codeBlackMessagesIssuedTracker, int? templateID, SavedMessageResponse savedMessage, List<GroupInfo> groupInfo, string accessToken)
        {
            int messageId = await this.CreateMessage(templateID, groupInfo, codeBlackFeedDetails, savedMessage.codeBlackMessageID, accessToken);

            if (messageId > 0)
            {
                CodeBlackMessageRecord codeBlackMessageRecord = new CodeBlackMessageRecord()
                {
                    TenantID = currentTenant.ID,
                    MessageID = messageId
                };
                await codeBlackMessagesIssuedTracker.RecordCodeBlackMessageForTenantAndMessageId(codeBlackMessageRecord);
                _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateNewMessage' >>>{Environment.NewLine}Successfully created and tracked new Code Black message{Environment.NewLine}messageID: {messageId}{Environment.NewLine}tenantID: {currentTenant.ID}{Environment.NewLine}");
            }
            else
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'CreateNewMessage' >>>{Environment.NewLine}Failed to create new Code Black message{Environment.NewLine}tenantID: {currentTenant.ID}{Environment.NewLine}");
            }
        }

        private async Task<TenantUserResponseDTO> GetTenantUserByTenantId(string usernameOrEmailAddress, int tenantId)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress) || tenantId <= 0)
            {
                return new TenantUserResponseDTO
                {
                    IsSuccess = false,
                    Message = "Invalid input parameters",
                    UserId = 0,
                    TenantId = tenantId
                };
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantId = tenantId
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetUserByTenantId",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<TenantUserResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result != null)
                        {
                            return result;
                        }
                        else
                        {
                            _logger.LogWarning(
                                "[Code Black] API returned null result for tenantId: {TenantId}, user: {Username}",
                                tenantId,
                                usernameOrEmailAddress
                            );
                            return new TenantUserResponseDTO
                            {
                                IsSuccess = false,
                                Message = "API returned null result",
                                UserId = 0,
                                TenantId = tenantId
                            };
                        }
                    }
                    else
                    {
                        _logger.LogWarning(
                            "[Code Black] API returned {StatusCode} for tenantId: {TenantId}, user: {Username}",
                            response.StatusCode,
                            tenantId,
                            usernameOrEmailAddress
                        );
                        return new TenantUserResponseDTO
                        {
                            IsSuccess = false,
                            Message = $"API returned {response.StatusCode}",
                            UserId = 0,
                            TenantId = tenantId
                        };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdByTenantId' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new TenantUserResponseDTO
                    {
                        IsSuccess = false,
                        Message = "HTTP request failed",
                        UserId = 0,
                        TenantId = tenantId
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdByTenantId' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new TenantUserResponseDTO
                    {
                        IsSuccess = false,
                        Message = "An error occurred",
                        UserId = 0,
                        TenantId = tenantId
                    };
                }
            }
        }

        private async Task<List<TenantUserResponseDTO>> GetTenantUsersByTenantIds(string usernameOrEmailAddress, List<int> tenantIds)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress) || tenantIds == null || !tenantIds.Any())
            {
                return new List<TenantUserResponseDTO>();
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantIds = tenantIds
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetUsersByTenantIds",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<UsersResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result?.IsSuccess == true)
                        {
                            return result.Users ?? new List<TenantUserResponseDTO>();
                        }
                        else
                        {
                            _logger.LogWarning(
                                "[Code Black] API returned failure for tenant IDs: {TenantIds}, user: {Username}. Message: {Message}",
                                string.Join(", ", tenantIds),
                                usernameOrEmailAddress,
                                result?.Message ?? "Unknown error"
                            );
                            return new List<TenantUserResponseDTO>();
                        }
                    }
                    else
                    {
                        _logger.LogWarning(
                            "[Code Black] API returned {StatusCode} for tenant IDs: {TenantIds}, user: {Username}",
                            response.StatusCode,
                            string.Join(", ", tenantIds),
                            usernameOrEmailAddress
                        );
                        return new List<TenantUserResponseDTO>();
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdsByTenantIds' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new List<TenantUserResponseDTO>();
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdsByTenantIds' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new List<TenantUserResponseDTO>();
                }
            }
        }

        private async Task<TenantUserResponseDTO> GetTenantUserByTenantName(string usernameOrEmailAddress, string tenantName)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress) || string.IsNullOrEmpty(tenantName))
            {
                return new TenantUserResponseDTO
                {
                    IsSuccess = false,
                    Message = "Invalid input parameters",
                    UserId = 0,
                    TenantName = tenantName
                };
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantName = tenantName
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetUserByTenantName",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<TenantUserResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result != null)
                        {
                            return result;
                        }
                        else
                        {
                            _logger.LogWarning(
                                "[Code Black] API returned null result for tenant: {TenantName}, user: {Username}",
                                tenantName,
                                usernameOrEmailAddress
                            );

                            return new TenantUserResponseDTO
                            {
                                IsSuccess = false,
                                Message = "API returned null result",
                                UserId = 0,
                                TenantName = tenantName
                            };
                        }
                    }
                    else
                    {
                        _logger.LogWarning(
                            "[Code Black] API returned {StatusCode} for tenant: {TenantName}, user: {Username}",
                            response.StatusCode,
                            tenantName,
                            usernameOrEmailAddress
                        );

                        return new TenantUserResponseDTO
                        {
                            IsSuccess = false,
                            Message = $"API returned {response.StatusCode}",
                            UserId = 0,
                            TenantName = tenantName
                        };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdByTenantName' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new TenantUserResponseDTO
                    {
                        IsSuccess = false,
                        Message = "HTTP request failed",
                        UserId = 0,
                        TenantName = tenantName
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdByTenantName' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new TenantUserResponseDTO
                    {
                        IsSuccess = false,
                        Message = "An error occurred",
                        UserId = 0,
                        TenantName = tenantName
                    };
                }
            }
        }

        private async Task<List<TenantUserResponseDTO>> GetTenantUsersByTenantNames(string usernameOrEmailAddress, List<string> tenantNames)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress) || tenantNames == null || !tenantNames.Any())
            {
                return new List<TenantUserResponseDTO>();
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantNames = tenantNames
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetUsersByTenantNames",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<UsersResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result?.IsSuccess == true)
                        {
                            return result.Users ?? new List<TenantUserResponseDTO>();
                        }
                        else
                        {
                            _logger.LogWarning(
                                "[Code Black] API returned failure for tenants: {TenantNames}, user: {Username}. Message: {Message}",
                                string.Join(", ", tenantNames),
                                usernameOrEmailAddress,
                                result?.Message ?? "Unknown error"
                            );
                            return new List<TenantUserResponseDTO>();
                        }
                    }
                    else
                    {
                        _logger.LogWarning(
                            "[Code Black] API returned {StatusCode} for tenants: {TenantNames}, user: {Username}",
                            response.StatusCode,
                            string.Join(", ", tenantNames),
                            usernameOrEmailAddress
                        );
                        return new List<TenantUserResponseDTO>();
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdsByTenantNames' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new List<TenantUserResponseDTO>();
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetUserIdsByTenantNames' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new List<TenantUserResponseDTO>();
                }
            }
        }

        public async Task<TenantUserAccessTokenResponseDTO> GetAccessTokenForUserByTenantId(string usernameOrEmailAddress, int tenantId)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress))
            {
                return new TenantUserAccessTokenResponseDTO
                {
                    IsSuccess = false,
                    Message = "Invalid input parameters",
                    UserId = 0
                };
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantId = tenantId
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetAccessTokenForUser",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<TenantUserAccessTokenResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result != null)
                        {
                            return result;
                        }
                        else
                        {
                            _logger.LogWarning(
                            "API returned null result for user: {Username}",
                            usernameOrEmailAddress
                        );
                            return new TenantUserAccessTokenResponseDTO
                            {
                                IsSuccess = false,
                                Message = "API returned null result",
                                UserId = 0
                            };
                        }
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        _logger.LogWarning(
                            "API returned {StatusCode} for user: {Username}. Response: {Error}",
                            response.StatusCode,
                            usernameOrEmailAddress,
                            errorContent
                        );

                        return new TenantUserAccessTokenResponseDTO
                        {
                            IsSuccess = false,
                            Message = $"API returned {response.StatusCode}",
                            UserId = 0
                        };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetAccessTokenForUserAsync' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);

                    return new TenantUserAccessTokenResponseDTO
                    {
                        IsSuccess = false,
                        Message = "HTTP request failed",
                        UserId = 0
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetAccessTokenForUserAsync' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);

                    return new TenantUserAccessTokenResponseDTO
                    {
                        IsSuccess = false,
                        Message = "An error occurred",
                        UserId = 0
                    };
                }
            }
        }

        public async Task<TenantUserAccessTokenResponseDTO> GetAccessTokenForUserByTenantName(string usernameOrEmailAddress, string tenantName)
        {
            if (string.IsNullOrEmpty(API_URL) || string.IsNullOrEmpty(usernameOrEmailAddress))
            {
                return new TenantUserAccessTokenResponseDTO
                {
                    IsSuccess = false,
                    Message = "Invalid input parameters",
                    UserId = 0
                };
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);

                try
                {
                    var requestData = new
                    {
                        UsernameOrEmailAddress = usernameOrEmailAddress,
                        TenantName = tenantName
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/TokenAuth/GetAccessTokenForUser",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<TenantUserAccessTokenResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result != null)
                        {
                            return result;
                        }
                        else
                        {
                            _logger.LogWarning(
                            "API returned null result for user: {Username}",
                            usernameOrEmailAddress
                        );
                            return new TenantUserAccessTokenResponseDTO
                            {
                                IsSuccess = false,
                                Message = "API returned null result",
                                UserId = 0
                            };
                        }
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        _logger.LogWarning(
                            "API returned {StatusCode} for user: {Username}. Response: {Error}",
                            response.StatusCode,
                            usernameOrEmailAddress,
                            errorContent
                        );

                        return new TenantUserAccessTokenResponseDTO
                        {
                            IsSuccess = false,
                            Message = $"API returned {response.StatusCode}",
                            UserId = 0
                        };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetAccessTokenForUserAsync' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);

                    return new TenantUserAccessTokenResponseDTO
                    {
                        IsSuccess = false,
                        Message = "HTTP request failed",
                        UserId = 0
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetAccessTokenForUserAsync' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);

                    return new TenantUserAccessTokenResponseDTO
                    {
                        IsSuccess = false,
                        Message = "An error occurred",
                        UserId = 0
                    };
                }
            }
        }

        private async Task<CodeBlackMessagesAnalysisByTenantIdsResponseDTO> AnalyzeCodeBlackMessagesByTenantIds(List<int> tenantIds)
        {
            if (string.IsNullOrEmpty(API_URL) || tenantIds == null || !tenantIds.Any())
            {
                return new CodeBlackMessagesAnalysisByTenantIdsResponseDTO
                {
                    IsSuccess = false,
                    Message = "Invalid input parameters"
                };
            }

            using (var client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(120); // Longer timeout for batch processing                client.Timeout = TimeSpan.FromSeconds(120); // Longer timeout for batch processing

                try
                {
                    var requestData = new CodeBlackMessagesAnalysisByTenantIdsRequestDTO
                    {
                        TenantIds = tenantIds
                    };

                    var response = await client.PostAsJsonAsync(
                        $"{API_URL}/api/CodeBlack/AnalyzeCodeBlackMessagesByTenantIds",
                        requestData
                    );

                    if (response.IsSuccessStatusCode)
                    {
                        var responseBody = await response.Content.ReadAsStringAsync();

                        // Deserialize the ABP wrapper
                        var wrapper = JsonConvert.DeserializeObject<AbpResponseWrapper<CodeBlackMessagesAnalysisByTenantIdsResponseDTO>>(responseBody);
                        var result = wrapper?.Result;

                        if (result != null)
                        {
                            return result;
                        }
                        else
                        {
                            _logger.LogWarning(
                                "[Code Black] API returned null result for tenant IDs: {TenantIds}",
                                string.Join(", ", tenantIds)
                            );
                            return new CodeBlackMessagesAnalysisByTenantIdsResponseDTO
                            {
                                IsSuccess = false,
                                Message = "API returned null result"
                            };
                        }
                    }
                    else
                    {
                        _logger.LogWarning(
                            "[Code Black] API returned {StatusCode} for tenant IDs: {TenantIds}",
                            response.StatusCode,
                            string.Join(", ", tenantIds)
                        );
                        return new CodeBlackMessagesAnalysisByTenantIdsResponseDTO
                        {
                            IsSuccess = false,
                            Message = $"API returned {response.StatusCode}"
                        };
                    }
                }
                catch (HttpRequestException ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'AnalyzeCodeBlackMessagesByTenantIds' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new CodeBlackMessagesAnalysisByTenantIdsResponseDTO
                    {
                        IsSuccess = false,
                        Message = "HTTP request failed"
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'AnalyzeCodeBlackMessagesByTenantIds' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
                    return new CodeBlackMessagesAnalysisByTenantIdsResponseDTO
                    {
                        IsSuccess = false,
                        Message = "An error occurred"
                    };
                }
            }
        }

        private async Task InitializeProcessCodeBlackCreation(CodeBlackTenant tenant, CodeBlackResultDTO codeBlackResult, TenantUserResponseDTO user, TenantCodeBlackManager detectCodeBlackRunner)
        {
            try
            {
                var tenantUserAccessTokenResponse = await GetAccessTokenForUserByTenantId(user.Username, tenant.ID);

                await ProcessCodeBlackCreation(tenant, codeBlackResult, user, detectCodeBlackRunner, tenantUserAccessTokenResponse.AccessToken);
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'InitializeProcessCodeBlackCreation' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}");
            }
        }

        // Helper method to process Code Black message creation
        private async Task ProcessCodeBlackCreation(CodeBlackTenant tenant, CodeBlackResultDTO codeBlackResult, TenantUserResponseDTO user, TenantCodeBlackManager detectCodeBlackRunner, string accessToken)
        {
            try
            {
                _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Processing Code Black creation for tenant: {tenant.TenantName}{Environment.NewLine}");

                var templateID = await detectCodeBlackRunner.GetTemplateIDFromUserID(user.UserId);
                if (!templateID.HasValue)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}No templateID found{Environment.NewLine}userID: {user.UserId}{Environment.NewLine}tenant: {tenant.TenantName}{Environment.NewLine}");
                    return;
                }

                var savedMessage = await GetFavoriteMessage(SAVED_MESSAGE_TAG, tenant.ID, user.UserId);
                if (savedMessage == null)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Missing Saved Favorite{Environment.NewLine}Required Saved Favorite with Tag: '{SAVED_MESSAGE_TAG}'{Environment.NewLine}tenantID: {tenant.ID}{Environment.NewLine}");
                    return;
                }

                var groupInfo = await GetMessageTotems(tenant.ID);
                if (groupInfo.Count == 0)
                {
                    _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Missing OIS groups{Environment.NewLine}Required OIS group: '{CODE_BLACK_OIS_GROUP_NAME}'{Environment.NewLine}tenantID: {tenant.ID}{Environment.NewLine}");
                    return;
                }

                var codeBlackMessagesIssuedTracker = new CodeBlackMessagesIssuedTracker(_logger);
                await CreateNewMessage(tenant, codeBlackResult.FeedDetails, codeBlackMessagesIssuedTracker, templateID, savedMessage, groupInfo, accessToken);
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'ProcessCodeBlackCreation' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}");
            }
        }

        private async Task InitializeProcessCodeBlackExpiration(CodeBlackTenant tenant, TenantUserResponseDTO user)
        {
            try
            {
                var tenantUserAccessTokenResponse = await GetAccessTokenForUserByTenantId(user.Username, tenant.ID);

                await ProcessCodeBlackExpiration(tenant, user, tenantUserAccessTokenResponse.AccessToken);
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'InitializeProcessCodeBlackExpiration' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}");
            }
        }

        // Helper method to process Code Black message expiration
        private async Task ProcessCodeBlackExpiration(CodeBlackTenant tenant, TenantUserResponseDTO user, string accessToken)
        {
            try
            {
                _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Processing Code Black expiration for tenant: {tenant.TenantName}{Environment.NewLine}");

                bool expiredSuccessfully = await ExpireOISMessage(user.UserId, tenant.ID, accessToken);

                if (expiredSuccessfully)
                {
                    var codeBlackMessagesIssuedTracker = new CodeBlackMessagesIssuedTracker(_logger);
                    await codeBlackMessagesIssuedTracker.RemoveTrackMessage(tenant.ID);
                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Successfully expired messages and removed tracking{Environment.NewLine}tenantID: {tenant.ID}{Environment.NewLine}");
                }
                else
                {
                    _logger.LogWarning($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Failed to expire some messages{Environment.NewLine}Tracking not removed...{Environment.NewLine}tenantID: {tenant.ID}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'ProcessCodeBlackExpiration' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}");
            }
        }

        // Helper method to execute tasks with concurrency limit
        private async Task ExecuteWithConcurrencyLimit(IEnumerable<Task> tasks, int maxConcurrency)
        {
            var semaphore = new SemaphoreSlim(maxConcurrency);
            var taskList = tasks.Select(async task =>
            {
                await semaphore.WaitAsync();
                try
                {
                    await task;
                }
                finally
                {
                    semaphore.Release();
                }
            });

            await Task.WhenAll(taskList);
        }
    }
}