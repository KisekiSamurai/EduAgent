using System.Text.Json;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EduAgent.Shared.Services;

public class RedisService : IDisposable
{
    private readonly ILogger? _logger;
    private ConnectionMultiplexer? _redis;
    private IDatabase? _db;
    private ISubscriber? _subscriber;

    public const string StatusKeyPrefix = "agent:status:";
    public const string CommandChannel = "channel:commands";
    public const string HeartbeatChannel = "channel:heartbeat";
    public const int StatusTtlSeconds = 60;

    public RedisService(string connectionString, ILogger? logger = null)
    {
        _logger = logger;
        Connect(connectionString);
    }

    private void Connect(string connectionString)
    {
        try
        {
            _redis = ConnectionMultiplexer.Connect(connectionString);
            _db = _redis.GetDatabase();
            _subscriber = _redis.GetSubscriber();
            _logger?.LogInformation("Connected to Redis");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to connect to Redis");
            throw;
        }
    }

    public async Task SetAgentStatusAsync(string macAddress, object status)
    {
        if (_db == null) return;

        var key = $"{StatusKeyPrefix}{macAddress}";
        var json = JsonSerializer.Serialize(status);
        await _db.StringSetAsync(key, json, TimeSpan.FromSeconds(StatusTtlSeconds));
        _logger?.LogDebug("Agent status updated: {MAC}", macAddress);
    }

    public async Task<string?> GetAgentStatusAsync(string macAddress)
    {
        if (_db == null) return null;

        var key = $"{StatusKeyPrefix}{macAddress}";
        return await _db.StringGetAsync(key);
    }

    public async Task<bool> IsAgentOnlineAsync(string macAddress)
    {
        if (_db == null) return false;

        var key = $"{StatusKeyPrefix}{macAddress}";
        return await _db.KeyExistsAsync(key);
    }

    public async Task<List<string>> GetOnlineAgentsAsync()
    {
        if (_db == null || _redis == null) return new List<string>();

        var endpoints = _redis.GetEndPoints();
        var server = _redis.GetServer(endpoints.First());
        var keys = server.Keys(pattern: $"{StatusKeyPrefix}*");

        return keys.Select(k => k.ToString().Replace(StatusKeyPrefix, "")).ToList();
    }

    public async Task PublishCommandAsync(object command)
    {
        if (_subscriber == null) return;

        var json = JsonSerializer.Serialize(command);
        await _subscriber.PublishAsync(CommandChannel, json);
        _logger?.LogDebug("Command published to channel");
    }

    public async Task SubscribeToCommandsAsync(Action<string> handler)
    {
        if (_subscriber == null) return;

        await _subscriber.SubscribeAsync(CommandChannel, (channel, message) =>
        {
            handler(message.ToString());
        });

        _logger?.LogInformation("Subscribed to command channel");
    }

    public async Task SubscribeToHeartbeatAsync(Action<string> handler)
    {
        if (_subscriber == null) return;

        await _subscriber.SubscribeAsync(HeartbeatChannel, (channel, message) =>
        {
            handler(message.ToString());
        });

        _logger?.LogInformation("Subscribed to heartbeat channel");
    }

    public void Dispose()
    {
        _subscriber?.UnsubscribeAll();
        _redis?.Dispose();
    }
}
