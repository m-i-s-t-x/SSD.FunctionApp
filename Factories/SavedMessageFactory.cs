using SSD.FunctionApp.Models.CodeBlack;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SSD.FunctionApp.Factories
{
    public static class SavedMessageFactory
    {
        public static SavedMessageRequest CreateSavedMessage(string messageHeader, string messageBody, int codeBlackMessage, List<int> locationIds, List<string> totems, int templateTypeIn, int treeIDin)
        {
            DateTime currentDateTime = DateTime.UtcNow;

            SavedMessageRequest savedMessageRequest = new SavedMessageRequest()
            {
                messageHeading = messageHeader ?? "Code Black Alert",
                messageText = messageBody ?? "A Code Black incident has been detected.",
                messageImage = "",
                incidentType = 1,
                scheduledExpiry = currentDateTime.AddDays(365),
                expiryDate = currentDateTime.AddDays(365),
                fromDate = currentDateTime,
                templateType = $"{templateTypeIn}",
                ccilref = "0",
                url = "https://",
                isDisabledTouch = true,
                isBSLMessage = false,
                preDefined = null,
                templateBGColor = "rgb(36 232 0)",
                bgColor = "rgb(36 232 0)",
                bslMessageEdited = false,
                secondsBetweenPages = 0,
                oisTemplateEnum = 16,
                isCodeBlack = true,
                codeBlackMessageID = codeBlackMessage,
                treeID = $@"{treeIDin}",
                locationData = locationIds != null && locationIds.Any() ? string.Join("x", locationIds) : string.Empty,
                locationText = totems != null && totems.Any() ? string.Join("x", totems) : string.Empty,
                messageTag = string.Empty,
                messageType = 4
            };

            return savedMessageRequest;
        }
    }
}