// EduAgent 内存缓存服务 (替代 Redis)
// 作者: Kiseki
// 使用 ConcurrentDictionary + 定时清理 实现 TTL 缓存
// 使用事件机制 实现 Pub/Sub

using System.Collections.Concurrent;
using System.Text.Json;

namespace EduAgent.Server;

public class AgentStatusEntry
{
    public string Json { get; set; } = "{}";
    public DateTime ExpiresAt { get; set; }
}

public class RedisService : IDisposable
{
    private readonly ILogger<RedisService> _logger;
    private readonly ConcurrentDictionary<string, AgentStatusEntry> _statusCache = new();
    private readonly ConcurrentDictionary<string, List<Action<string>>> _subscribers = new();
    private readonly Timer _cleanupTimer;

    public const string StatusKeyPrefix = "agent:status:";
    public const string CommandChannel = "channel:commands";
    public const int StatusTtlSeconds = 60;

    public RedisService(ILogger<RedisService> logger)
    {
        _logger = logger;
        // 每 10 秒清理过期状态
        _cleanupTimer = new Timer(CleanupExpired, null, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
        _logger.LogInformation("In-memory cache service started");
    }

    private void CleanupExpired(object? state)
    {
        var now = DateTime.UtcNow;
        var expiredKeys = _statusCache
            .Where(kv => kv.Value.ExpiresAt <= now)
            .Select(kv => kv.Key)
            .ToList();

        foreach (var key in expiredKeys)
        {
            _statusCache.TryRemove(key, out _);
        }
    }

    public Task SetAgentStatusAsync(string macAddress, object status)
    {
        var key = $"{StatusKeyPrefix}{macAddress}";
        var json = JsonSerializer.Serialize(status);
        _statusCache[key] = new AgentStatusEntry
        {
            Json = json,
            ExpiresAt = DateTime.UtcNow.AddSeconds(StatusTtlSeconds)
        };
        return Task.CompletedTask;
    }

    public Task<string?> GetAgentStatusAsync(string macAddress)
    {
        var key = $"{StatusKeyPrefix}{macAddress}";
        if (_statusCache.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTime.UtcNow)
        {
            return Task.FromResult<string?>(entry.Json);
        }
        return Task.FromResult<string?>(null);
    }

    public Task<bool> IsAgentOnlineAsync(string macAddress)
    {
        var key = $"{StatusKeyPrefix}{macAddress}";
        var online = _statusCache.TryGetValue(key, out var entry) && entry.ExpiresAt > DateTime.UtcNow;
        return Task.FromResult(online);
    }

    public Task<List<string>> GetOnlineAgentsAsync()
    {
        var now = DateTime.UtcNow;
        var online = _statusCache
            .Where(kv => kv.Key.StartsWith(StatusKeyPrefix) && kv.Value.ExpiresAt > now)
            .Select(kv => kv.Key.Replace(StatusKeyPrefix, ""))
            .ToList();
        return Task.FromResult(online);
    }

    public Task PublishCommandAsync(object command)
    {
        var json = JsonSerializer.Serialize(command);
        if (_subscribers.TryGetValue(CommandChannel, out var handlers))
        {
            foreach (var handler in handlers)
            {
                try { handler(json); } catch { }
            }
        }
        return Task.CompletedTask;
    }

    public Task SubscribeToCommandsAsync(Action<string> handler)
    {
        _subscribers.AddOrUpdate(
            CommandChannel,
            new List<Action<string>> { handler },
            (key, list) => { list.Add(handler); return list; });
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}
