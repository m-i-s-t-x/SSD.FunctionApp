using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace SSD.FunctionApp.Models.TenantUser.Response.DTO
{
    public class UsersResponseDTO
    {
        [JsonProperty("users")]
        public List<TenantUserResponseDTO> Users { get; set; } = new List<TenantUserResponseDTO>();

        [JsonProperty("isSuccess")]
        public bool IsSuccess { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }
    }
}