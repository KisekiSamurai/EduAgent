using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using EduAgent.Shared.Models;
using EduAgent.Shared.Services;
using Microsoft.Extensions.Logging;

namespace ServerA;

public class WebSocketHandler
{
    private readonly ILogger<WebSocketHandler> _logger;
    private readonly RedisService _redis;
    private readonly ConcurrentDictionary<string, WebSocket> _connections = new();

    public WebSocketHandler(ILogger<WebSocketHandler> logger, RedisService redis)
    {
        _logger = logger;
        _redis = redis;
    }

    public async Task HandleWebSocketAsync(WebSocket socket, string macAddress)
    {
        _connections[macAddress] = socket;
        _logger.LogInformation("Client connected: {MAC}", macAddress);

        try
        {
            // 订阅命令频道
            await _redis.SubscribeToCommandsAsync(async message =>
            {
                try
                {
                    var command = JsonSerializer.Deserialize<AgentCommandMessage>(message);
                    if (command != null && (command.TargetMac == macAddress || command.TargetMac == "ALL"))
                    {
                        await SendToClientAsync(socket, command);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to process command");
                }
            });

            // 监听客户端消息
            await ReceiveMessagesAsync(socket, macAddress);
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

    private async Task ReceiveMessagesAsync(WebSocket socket, string macAddress)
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
                await ProcessClientMessageAsync(macAddress, message);
            }
        }
    }

    private async Task ProcessClientMessageAsync(string macAddress, string message)
    {
        try
        {
            var heartbeat = JsonSerializer.Deserialize<HeartbeatMessage>(message);
            if (heartbeat != null)
            {
                // 更新 Redis 状态
                await _redis.SetAgentStatusAsync(macAddress, new
                {
                    heartbeat.IpAddress,
                    heartbeat.Hostname,
                    heartbeat.OsVersion,
                    heartbeat.MemoryUsageMb,
                    heartbeat.CpuUsage,
                    LastSeen = DateTime.UtcNow
                });

                // 发布心跳到频道
                await _redis.PublishCommandAsync(new { Type = "HEARTBEAT", Data = heartbeat });

                _logger.LogDebug("Heartbeat received from {MAC}", macAddress);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process client message");
        }
    }

    private async Task SendToClientAsync(WebSocket socket, object data)
    {
        if (socket.State != WebSocketState.Open) return;

        try
        {
            var json = JsonSerializer.Serialize(data);
            var buffer = Encoding.UTF8.GetBytes(json);
            await socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send to client");
        }
    }

    public async Task BroadcastCommandAsync(AgentCommandMessage command)
    {
        await _redis.PublishCommandAsync(command);
        _logger.LogInformation("Command broadcast: {Type} to {MAC}", command.Type, command.TargetMac);
    }

    public int GetConnectionCount() => _connections.Count;

    public List<string> GetConnectedMacs() => _connections.Keys.ToList();
}
