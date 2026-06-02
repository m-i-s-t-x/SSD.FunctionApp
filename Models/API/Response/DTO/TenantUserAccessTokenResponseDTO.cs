using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace SSD.FunctionApp.Models.API.Response.DTO
{
    public class TenantUserAccessTokenResponseDTO
    {
        [JsonProperty("userId")]
        public long UserId { get; set; }
        [JsonProperty("username")]
        public string Username { get; set; }
        [JsonProperty("emailAddress")]
        public string EmailAddress { get; set; }
        [JsonProperty("tenantId")]
        public int TenantId { get; set; }
        [JsonProperty("tenantName")]
        public string TenantName { get; set; }
        [JsonProperty("accessToken")]
        public string AccessToken { get; set; }
        [JsonProperty("isSuccess")]
        public bool IsSuccess { get; set; }
        [JsonProperty("message")]
        public string Message { get; set; }
    }
}
