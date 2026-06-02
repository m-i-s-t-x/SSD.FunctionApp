using System;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Dapper;
using SSD.FunctionApp.Models.CodeBlack;

namespace SSD.FunctionApp.BL
{
    public class CodeBlackMessagesIssuedTracker
    {
        private ILogger _logger;
        public CodeBlackMessagesIssuedTracker(ILogger logger)
        {
            _logger = logger;
        }

        public async Task<bool> GetMessageIDFromTenant(int tenantID)
        {
            bool result = false;

            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (IDbConnection conn = new SqlConnection(connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@tenantid", tenantID);
                    var sql = "SELECT TOP 1 MessageID FROM CodeBlackMessagesIssued WHERE TenantID = @tenantid";
                    var messageID = await conn.QuerySingleOrDefaultAsync<int?>(sql, parameters);

                    result = messageID.HasValue && messageID.Value > 0;

                    _logger.LogDebug($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'GetMessageIDFromTenant' >>>{Environment.NewLine}tenantID: {tenantID}{Environment.NewLine}Result: {result}{Environment.NewLine}messageID: {messageID}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'GetMessageIDFromTenant' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
            return result;
        }

        public async Task RecordCodeBlackMessageForTenantAndMessageId(CodeBlackMessageRecord codeBlackMessageRecord)
        {
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (IDbConnection conn = new SqlConnection(connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@TenantID", codeBlackMessageRecord.TenantID);
                    parameters.Add("@MessageID", codeBlackMessageRecord.MessageID);
                    parameters.Add("@CreationTime", DateTime.UtcNow);

                    string query = @"INSERT INTO CodeBlackMessagesIssued (TenantID, MessageID, CreationTime) 
                                   VALUES (@TenantID, @MessageID, @CreationTime)";

                    var rowsAffected = await conn.ExecuteAsync(query, parameters);
                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'RecordCodeBlackMessageForTenantAndMessageId' >>>{Environment.NewLine}Recorded Code Black message{Environment.NewLine}tenantID: {codeBlackMessageRecord.TenantID}{Environment.NewLine}messageID: {codeBlackMessageRecord.MessageID}{Environment.NewLine}Rows Affected: {rowsAffected}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'RecordCodeBlackMessageForTenantAndMessageId' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
        }

        internal async Task RemoveTrackMessage(int tenantID)
        {
            try
            {
                var connectionString = Environment.GetEnvironmentVariable("DBConnectionString");
                using (IDbConnection conn = new SqlConnection(connectionString))
                {
                    var parameters = new DynamicParameters();
                    parameters.Add("@tenantID", tenantID);
                    var sql = "DELETE FROM CodeBlackMessagesIssued WHERE TenantID = @tenantID";
                    var rowsAffected = await conn.ExecuteAsync(sql, parameters);
                    _logger.LogInformation($@"{Environment.NewLine}[Code Black]{Environment.NewLine}InSide 'RemoveTrackMessage' >>>{Environment.NewLine}Removed {rowsAffected} tracking {(rowsAffected != 1 ? "records" : "record")}{Environment.NewLine}tenant: {tenantID}{Environment.NewLine}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($@"{Environment.NewLine}[Code Black]{Environment.NewLine}Error inside 'RemoveTrackMessage' >>>{Environment.NewLine}Message: {ex.Message}{Environment.NewLine}InnerException: {ex.InnerException}{Environment.NewLine}StackTrace: {ex.StackTrace}{Environment.NewLine}", ex.Message, ex.InnerException, ex.StackTrace);
            }
        }
    }
}