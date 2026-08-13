// EduAgent WebSocket 管理器
// 作者: Kiseki

using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace EduAgent.Server;

public class WebSocketManager : IDisposable
{
    private readonly ILogger<WebSocketManager> _logger;
    private readonly RedisService _redis;
    private readonly ConcurrentDictionary<string, WebSocket> _connections = new();

    public WebSocketManager(ILogger<WebSocketManager> logger, RedisService redis)
    {
        _logger = logger;
        _redis = redis;
    }

    public async Task HandleConnectionAsync(WebSocket socket, string macAddress)
    {
        _connections[macAddress] = socket;
        _logger.LogInformation("Client connected: {MAC}", macAddress);

        try
        {
            var buffer = new byte[65536];
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
                    break;
                }
                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    await ProcessMessageAsync(macAddress, message);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WebSocket error for {MAC}", macAddress);
        }
        finally
        {
            _connections.TryRemove(macAddress, out _);
            _logger.LogInformation("Client disconnected: {MAC}", macAddress);
        }
    }

    private async Task ProcessMessageAsync(string macAddress, string message)
    {
        try
        {
            var json = JsonSerializer.Deserialize<JsonElement>(message);
            if (json.TryGetProperty("type", out var type))
            {
                var typeStr = type.GetString();
                if (typeStr == "heartbeat")
                {
                    await _redis.SetAgentStatusAsync(macAddress, new
                    {
                        IpAddress = json.GetProperty("ipAddress").GetString(),
                        Hostname = json.GetProperty("hostname").GetString(),
                        OsVersion = json.GetProperty("osVersion").GetString(),
                        MemoryUsageMb = json.GetProperty("memoryUsageMb").GetInt64(),
                        CpuUsage = json.GetProperty("cpuUsage").GetDouble(),
                        LastSeen = DateTime.UtcNow
                    });
                }
            }
        }
        catch { }
    }

    public async Task BroadcastAsync(string message)
    {
        var buffer = Encoding.UTF8.GetBytes(message);
        foreach (var (mac, socket) in _connections)
        {
            if (socket.State == WebSocketState.Open)
            {
                try
                {
                    await socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
                }
                catch { }
            }
        }
    }

    public async Task SendToClientAsync(string macAddress, string message)
    {
        if (_connections.TryGetValue(macAddress, out var socket) && socket.State == WebSocketState.Open)
        {
            var buffer = Encoding.UTF8.GetBytes(message);
            await socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }

    public int GetConnectionCount() => _connections.Count;
    public List<string> GetConnectedMacs() => _connections.Keys.ToList();

    public void Dispose()
    {
        foreach (var socket in _connections.Values)
        {
            socket?.Dispose();
        }
    }
}
