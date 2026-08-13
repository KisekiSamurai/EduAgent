// EduAgent 设备仓库 (SQLite)
// 作者: Kiseki

using System.Data;
using Dapper;
using Microsoft.Data.Sqlite;

namespace EduAgent.Server;

public class Device
{
    public string MacAddress { get; set; } = string.Empty;
    public string LocationCode { get; set; } = string.Empty;
    public string LastIp { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public bool IsOnline { get; set; }
    public DateTime LastSyncAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BlacklistRule
{
    public int RuleId { get; set; }
    public string DomainKeyword { get; set; } = string.Empty;
    public string TargetScope { get; set; } = "GLOBAL";
    public int Status { get; set; } = 1;
    public DateTime CreatedAt { get; set; }
}

public class CommandLog
{
    public long LogId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string CommandType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public string? Response { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DeviceRepository : IDisposable
{
    private readonly string _connectionString;
    private readonly ILogger<DeviceRepository>? _logger;

    public DeviceRepository(ILogger<DeviceRepository> logger, IConfiguration configuration)
    {
        var dbPath = Path.Combine(AppContext.BaseDirectory, "eduagent.db");
        _connectionString = $"Data Source={dbPath}";
        _logger = logger;
        InitializeDatabase();
    }

    private IDbConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        return conn;
    }

    private void InitializeDatabase()
    {
        try
        {
            using var conn = CreateConnection();
            conn.Execute(@"
                CREATE TABLE IF NOT EXISTS devices (
                    mac_address TEXT PRIMARY KEY,
                    location_code TEXT DEFAULT '',
                    last_ip TEXT DEFAULT '',
                    hostname TEXT DEFAULT '',
                    os_version TEXT DEFAULT '',
                    is_online INTEGER DEFAULT 0,
                    last_sync_at TEXT DEFAULT CURRENT_TIMESTAMP,
                    created_at TEXT DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS blacklists (
                    rule_id INTEGER PRIMARY KEY AUTOINCREMENT,
                    domain_keyword TEXT NOT NULL,
                    target_scope TEXT DEFAULT 'GLOBAL',
                    status INTEGER DEFAULT 1,
                    created_at TEXT DEFAULT CURRENT_TIMESTAMP
                );

                CREATE TABLE IF NOT EXISTS command_logs (
                    log_id INTEGER PRIMARY KEY AUTOINCREMENT,
                    mac_address TEXT NOT NULL,
                    command_type TEXT NOT NULL,
                    payload TEXT DEFAULT '',
                    status TEXT DEFAULT 'PENDING',
                    response TEXT,
                    created_at TEXT DEFAULT CURRENT_TIMESTAMP
                );
            ");
            _logger?.LogInformation("SQLite database initialized");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to initialize database");
        }
    }

    public async Task<int> UpsertDeviceAsync(Device device)
    {
        const string sql = @"
            INSERT INTO devices (mac_address, location_code, last_ip, hostname, os_version, last_sync_at)
            VALUES (@MacAddress, @LocationCode, @LastIp, @Hostname, @OsVersion, @LastSyncAt)
            ON CONFLICT(mac_address) DO UPDATE SET
                last_ip=@LastIp, hostname=@Hostname, os_version=@OsVersion, last_sync_at=@LastSyncAt";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, device);
    }

    public async Task<Device?> GetDeviceAsync(string macAddress)
    {
        const string sql = "SELECT * FROM devices WHERE mac_address=@MacAddress";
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
        const string sql = "SELECT * FROM devices WHERE last_sync_at > datetime('now', '-60 seconds')";
        using var connection = CreateConnection();
        return await connection.QueryAsync<Device>(sql);
    }

    public async Task<int> AddBlacklistRuleAsync(BlacklistRule rule)
    {
        const string sql = "INSERT INTO blacklists (domain_keyword, target_scope, status) VALUES (@DomainKeyword, @TargetScope, @Status)";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, rule);
    }

    public async Task<int> DeleteBlacklistRuleAsync(int ruleId)
    {
        const string sql = "DELETE FROM blacklists WHERE rule_id=@RuleId";
        using var connection = CreateConnection();
        return await connection.ExecuteAsync(sql, new { RuleId = ruleId });
    }

    public async Task<IEnumerable<BlacklistRule>> GetActiveBlacklistRulesAsync()
    {
        const string sql = "SELECT * FROM blacklists WHERE status=1 ORDER BY rule_id";
        using var connection = CreateConnection();
        return await connection.QueryAsync<BlacklistRule>(sql);
    }

    public async Task<IEnumerable<BlacklistRule>> GetAllBlacklistRulesAsync()
    {
        const string sql = "SELECT * FROM blacklists ORDER BY rule_id";
        using var connection = CreateConnection();
        return await connection.QueryAsync<BlacklistRule>(sql);
    }

    public async Task<long> InsertCommandLogAsync(CommandLog log)
    {
        const string sql = "INSERT INTO command_logs (mac_address, command_type, payload, status) VALUES (@MacAddress, @CommandType, @Payload, @Status)";
        using var connection = CreateConnection();
        await connection.ExecuteAsync(sql, log);
        return connection.ExecuteScalar<long>("SELECT last_insert_rowid()");
    }

    public async Task<IEnumerable<CommandLog>> GetCommandLogsAsync(int limit = 100)
    {
        const string sql = "SELECT * FROM command_logs ORDER BY created_at DESC LIMIT @Limit";
        using var connection = CreateConnection();
        return await connection.QueryAsync<CommandLog>(sql, new { Limit = limit });
    }

    public void Dispose() { }
}
