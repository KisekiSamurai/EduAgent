using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using EduAgent.Common;
using EduAgent.Common.Models;
using Microsoft.Extensions.Logging;

namespace EduAgent.ModuleA.Services;

public class WebSocketClient : IDisposable
{
    private readonly ILogger? _logger;
    private ClientWebSocket? _socket;
    private CancellationTokenSource? _cts;
    private Task? _receiveTask;
    private bool _isConnected;
    private int _reconnectAttempts;

    public event Action<AgentCommand>? OnCommandReceived;
    public event Action? OnConnected;
    public event Action? OnDisconnected;

    public bool IsConnected => _isConnected;

    public WebSocketClient(ILogger? logger = null)
    {
        _logger = logger;
    }

    public async Task ConnectAsync(string url, CancellationToken ct = default)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                _socket = new ClientWebSocket();
                _socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);

                await _socket.ConnectAsync(new Uri(url), _cts.Token);
                _isConnected = true;
                _reconnectAttempts = 0;
                OnConnected?.Invoke();
                _logger?.LogInformation("Connected to server: {Url}", url);

                _receiveTask = Task.Run(() => ReceiveLoop(_cts.Token), _cts.Token);
                return;
            }
            catch (Exception ex)
            {
                _isConnected = false;
                _reconnectAttempts++;
                _logger?.LogWarning(ex, "Connection failed, attempt {Attempt}", _reconnectAttempts);

                if (_reconnectAttempts >= Constants.MaxReconnectAttempts)
                {
                    _logger?.LogError("Max reconnect attempts reached");
                    return;
                }

                await Task.Delay(Constants.ReconnectDelayMs, _cts.Token);
            }
        }
    }

    private async Task ReceiveLoop(CancellationToken ct)
    {
        var buffer = new byte[65536];

        try
        {
            while (_socket?.State == WebSocketState.Open && !ct.IsCancellationRequested)
            {
                var result = await _socket.ReceiveAsync(buffer, ct);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    _logger?.LogInformation("Server closed connection");
                    break;
                }

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    ProcessMessage(message);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (WebSocketException ex)
        {
            _logger?.LogError(ex, "WebSocket error");
        }
        finally
        {
            _isConnected = false;
            OnDisconnected?.Invoke();
        }
    }

    private void ProcessMessage(string message)
    {
        try
        {
            var command = JsonSerializer.Deserialize<AgentCommand>(message);
            if (command != null)
            {
                _logger?.LogInformation("Command received: {Type} - {Id}", command.Type, command.CommandId);
                OnCommandReceived?.Invoke(command);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to process message");
        }
    }

    public async Task SendAsync<T>(T data, CancellationToken ct = default)
    {
        if (_socket?.State != WebSocketState.Open) return;

        try
        {
            var json = JsonSerializer.Serialize(data);
            var buffer = Encoding.UTF8.GetBytes(json);
            await _socket.SendAsync(buffer, WebSocketMessageType.Text, true, ct);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to send message");
        }
    }

    public async Task SendHeartbeatAsync(HeartbeatData heartbeat, CancellationToken ct = default)
    {
        await SendAsync(heartbeat, ct);
    }

    public async Task SendResponseAsync(CommandResponse response, CancellationToken ct = default)
    {
        await SendAsync(response, ct);
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _socket?.Dispose();
        _cts?.Dispose();
    }
}
