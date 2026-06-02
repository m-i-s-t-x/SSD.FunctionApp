using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Dapper;
using SSD.FunctionApp.Models.CodeBlack;

namespace SSD.FunctionApp.BL
{
    public class TenantCodeBlackManager
    {
        private ILogger _logger;
        public TenantCodeBlackManager(ILogger logger)
        {
            _logger = logger;
        }

        public async Task<List<CodeBlackTenant>> GetTenantsWithTOCCodeAndFeedURLs()
        {
            var codeBlackTenants = new List<CodeBlackTenant>();
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (IDbConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT id AS ID, TOCCode AS TOCCode, FeedURL AS FeedURL, [name] AS TenantName FROM AbpTenants WHERE TOCCode IS NOT NULL AND FeedURL IS NOT NULL AND IsDeleted = 0";
                    var records = await conn.QueryAsync<CodeBlackTenant>(query);

                    foreach (var record in records)
                    {
                        _logger.LogDebug($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'GetTenantsWithTOCCodeAndFeedURLs' >>>{Environment.NewLine}tenantID: {record.ID}{Environment.NewLine}TOC Code: {record.TOCCode}{Environment.NewLine}Feed URL: {record.FeedURL}{Environment.NewLine}");
                        codeBlackTenants.Add(record);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetTenantsWithTOCCodeAndFeedURLs' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return codeBlackTenants;
        }

        public async Task<int?> GetTemplateIDFromUserID(long userID)
        {
            int? templateId = null;
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (IDbConnection conn = new SqlConnection(connectionString))
                {
                    string query = "SELECT menuaccess FROM AbpUsers WHERE id = @UserID AND IsDeleted = 0";
                    var menuAccess = await conn.QuerySingleOrDefaultAsync<string>(query, new { UserID = userID }); // Fetch all records for user

                    if (!string.IsNullOrEmpty(menuAccess))
                    {
                        var selectedMenuAccess = menuAccess.Split(',');
                        if (selectedMenuAccess.Length > 0 && int.TryParse(selectedMenuAccess[0], out int parsedTemplateId))
                        {
                            templateId = parsedTemplateId;
                            _logger.LogDebug($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'GetTemplateIDFromUserID' >>>{Environment.NewLine}templateID: {templateId}{Environment.NewLine}userID: {userID}{Environment.NewLine}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetTemplateIDFromUserID' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return templateId;
        }
    }
}