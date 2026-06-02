using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using SSD.FunctionApp.Models.CodeBlack.DTO;

namespace SSD.FunctionApp.Models.CodeBlack.Response.DTO
{
    public class CodeBlackMessagesAnalysisByTenantIdsResponseDTO
    {
        [JsonProperty("isCodeBlackAndIsTracked")]
        public Dictionary<int, CodeBlackResultDTO> IsCodeBlackAndIsTracked { get; set; } = new Dictionary<int, CodeBlackResultDTO>();

        [JsonProperty("isCodeBlackAndIsNotTracked")]
        public Dictionary<int, CodeBlackResultDTO> IsCodeBlackAndIsNotTracked { get; set; } = new Dictionary<int, CodeBlackResultDTO>();

        [JsonProperty("isNotCodeBlackAndIsTracked")]
        public Dictionary<int, CodeBlackResultDTO> IsNotCodeBlackAndIsTracked { get; set; } = new Dictionary<int, CodeBlackResultDTO>();

        [JsonProperty("isNotCodeBlackAndIsNotTracked")]
        public Dictionary<int, CodeBlackResultDTO> IsNotCodeBlackAndIsNotTracked { get; set; } = new Dictionary<int, CodeBlackResultDTO>();

        [JsonProperty("isSuccess")]
        public bool IsSuccess { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }
    }
}