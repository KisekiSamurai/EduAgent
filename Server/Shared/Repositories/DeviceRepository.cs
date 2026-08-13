using System.Data;
using Dapper;
using EduAgent.Shared.Models;
using Microsoft.Extensions.Logging;
using MySqlConnector;

namespace EduAgent.Shared.Repositories;

public class DeviceRepository
{
    private readonly string _connectionString;
    private readonly ILogger? _logger;

    public DeviceRepository(string connectionString, ILogger? logger = null)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    private IDbConnection CreateConnection() => new MySqlConnection(_connectionString);

    public async Task<int> UpsertDeviceAsync(Device device)
    {
        const string sql = @"
            INSERT INTO devices (mac_address, location_code, last_ip, hostname, os_version, last_sync_at)
            VALUES (@MacAddress, @LocationCode, @LastIp, @Hostname, @OsVersion, @LastSyncAt)
            ON DUPLICATE KEY UPDATE
                last_ip = @LastIp,
                hostname = @Hostname,
                os_version = @OsVersion,
                last_sync_at = @LastSyncAt";

        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, device);
    }

    public async Task<Device?> GetDeviceAsync(string macAddress)
    {
        const string sql = "SELECT * FROM devices WHERE mac_address = @MacAddress";
        using var connection = CreateConnection();
        return await connection.QueryFirstOrDefaultAsync<Device>(sql, new { MacAddress = macAddress });
    }

    public async Task<IEnumerable<Device>> GetAllDevicesAsync()
    {
        const string sql = "SELECT * FROM devices ORDER BY last_sync_at DESC";
        using var connection = CreateConnection();
        return await connection.QueryAsync<Device>(sql);
    }

    public async Task<IEnumerable<Device>> GetOnlineDevicesAsync()
    {
        const string sql = "SELECT * FROM devices WHERE last_sync_at > DATE_SUB(NOW(), INTERVAL 60 SECOND)";
        using var connection = CreateConnection();
        return await connection.QueryAsync<Device>(sql);
    }

    public async Task<int> UpdateDeviceOnlineStatusAsync(string macAddress, bool isOnline)
    {
        const string sql = "UPDATE devices SET is_online = @IsOnline WHERE mac_address = @MacAddress";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, new { MacAddress = macAddress, IsOnline = isOnline });
    }

    // 黑名单规则
    public async Task<int> AddBlacklistRuleAsync(BlacklistRule rule)
    {
        const string sql = @"
            INSERT INTO blacklists (domain_keyword, target_scope, status)
            VALUES (@DomainKeyword, @TargetScope, @Status)";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, rule);
    }

    public async Task<int> UpdateBlacklistRuleAsync(BlacklistRule rule)
    {
        const string sql = @"
            UPDATE blacklists
            SET domain_keyword = @DomainKeyword, target_scope = @TargetScope, status = @Status, updated_at = NOW()
            WHERE rule_id = @RuleId";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, rule);
    }

    public async Task<int> DeleteBlacklistRuleAsync(int ruleId)
    {
        const string sql = "DELETE FROM blacklists WHERE rule_id = @RuleId";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, new { RuleId = ruleId });
    }

    public async Task<IEnumerable<BlacklistRule>> GetActiveBlacklistRulesAsync(string scope = "GLOBAL")
    {
        const string sql = @"
            SELECT * FROM blacklists
            WHERE status = 1 AND (target_scope = 'GLOBAL' OR target_scope = @Scope)
            ORDER BY rule_id";
        using var connection = CreateConnection();
        return await connection.QueryAsync<BlacklistRule>(sql, new { Scope = scope });
    }

    public async Task<IEnumerable<BlacklistRule>> GetAllBlacklistRulesAsync()
    {
        const string sql = "SELECT * FROM blacklists ORDER BY rule_id";
        using var connection = CreateConnection();
        return await connection.QueryAsync<BlacklistRule>(sql);
    }

    // 命令日志
    public async Task<long> InsertCommandLogAsync(CommandLog log)
    {
        const string sql = @"
            INSERT INTO command_logs (mac_address, command_type, payload, status)
            VALUES (@MacAddress, @CommandType, @Payload, @Status);
            SELECT LAST_INSERT_ID();";
        using var connection = CreateConnection();
        return await connection.ExecuteScalarAsync<long>(sql, log);
    }

    public async Task<int> UpdateCommandLogStatusAsync(long logId, string status, string? response = null)
    {
        const string sql = @"
            UPDATE command_logs
            SET status = @Status, response = @Response, executed_at = NOW()
            WHERE log_id = @LogId";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, new { LogId = logId, Status = status, Response = response });
    }

    public async Task<IEnumerable<CommandLog>> GetCommandLogsAsync(string? macAddress = null, int limit = 100)
    {
        var sql = "SELECT * FROM command_logs";
        if (!string.IsNullOrEmpty(macAddress))
            sql += " WHERE mac_address = @MacAddress";
        sql += " ORDER BY created_at DESC LIMIT @Limit";

        using var connection = CreateConnection();
        return await connection.QueryAsync<CommandLog>(sql, new { MacAddress = macAddress, Limit = limit });
    }
}
