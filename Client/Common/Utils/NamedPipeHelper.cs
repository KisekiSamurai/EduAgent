using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace EduAgent.Common.Utils;

public class NamedPipeServer : IDisposable
{
    private readonly string _pipeName;
    private readonly ILogger? _logger;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;

    public event Action<string, string>? OnMessageReceived;
    public event Action? OnClientConnected;
    public event Action? OnClientDisconnected;

    public NamedPipeServer(string pipeName, ILogger? logger = null)
    {
        _pipeName = pipeName;
        _logger = logger;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listenTask = Task.Run(() => ListenLoop(_cts.Token));
        _logger?.LogInformation("Named pipe server started: {PipeName}", _pipeName);
    }

    private async Task ListenLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var pipeServer = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Message,
                    PipeOptions.Asynchronous);

                await pipeServer.WaitForConnectionAsync(ct);
                OnClientConnected?.Invoke();
                _logger?.LogInformation("Client connected to pipe");

                await HandleClient(pipeServer, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Pipe server error");
                await Task.Delay(1000, ct);
            }
        }
    }

    private async Task HandleClient(NamedPipeServerStream pipe, CancellationToken ct)
    {
        var buffer = new byte[65536];
        try
        {
            while (pipe.IsConnected && !ct.IsCancellationRequested)
            {
                var bytesRead = await pipe.ReadAsync(buffer, ct);
                if (bytesRead == 0) break;

                var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                var parts = message.Split('|', 2);
                if (parts.Length == 2)
                {
                    OnMessageReceived?.Invoke(parts[0], parts[1]);
                }
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Client handler error");
        }
        finally
        {
            OnClientDisconnected?.Invoke();
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listenTask?.Wait(3000);
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}

public class NamedPipeClient : IDisposable
{
    private readonly string _pipeName;
    private readonly ILogger? _logger;
    private NamedPipeClientStream? _pipe;

    public NamedPipeClient(string pipeName, ILogger? logger = null)
    {
        _pipeName = pipeName;
        _logger = logger;
    }

    public async Task<bool> ConnectAsync(int timeoutMs = 5000)
    {
        try
        {
            _pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            await _pipe.ConnectAsync(timeoutMs);
            _pipe.ReadMode = PipeTransmissionMode.Message;
            _logger?.LogInformation("Connected to pipe server");
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to connect to pipe server");
            return false;
        }
    }

    public async Task SendMessageAsync(string type, string payload)
    {
        if (_pipe == null || !_pipe.IsConnected) return;

        var message = $"{type}|{payload}";
        var data = Encoding.UTF8.GetBytes(message);
        await _pipe.WriteAsync(data);
        await _pipe.FlushAsync();
    }

    public async Task<string?> ReadMessageAsync(CancellationToken ct = default)
    {
        if (_pipe == null || !_pipe.IsConnected) return null;

        var buffer = new byte[65536];
        var bytesRead = await _pipe.ReadAsync(buffer, ct);
        return bytesRead > 0 ? Encoding.UTF8.GetString(buffer, 0, bytesRead) : null;
    }

    public void Dispose()
    {
        _pipe?.Dispose();
    }
}

public static class PipeProtocol
{
    public static string Serialize<T>(T obj) => JsonSerializer.Serialize(obj);

    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json);
}
