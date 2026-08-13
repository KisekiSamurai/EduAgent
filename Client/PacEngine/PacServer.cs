using System.Net;
using System.Text;
using Microsoft.Extensions.Logging;

namespace EduAgent.PacEngine;

public class PacServer : IDisposable
{
    private readonly PacGenerator _pacGenerator;
    private readonly ILogger? _logger;
    private HttpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _listenTask;
    private readonly int _port;

    public PacServer(PacGenerator pacGenerator, int port = 49999, ILogger? logger = null)
    {
        _pacGenerator = pacGenerator;
        _port = port;
        _logger = logger;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
        _listener.Start();

        _listenTask = Task.Run(() => ListenLoop(_cts.Token));
        _logger?.LogInformation("PAC server started on port {Port}", _port);
    }

    private async Task ListenLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && _listener?.IsListening == true)
        {
            try
            {
                var context = await _listener.GetContextAsync();
                _ = Task.Run(() => HandleRequest(context), ct);
            }
            catch (HttpListenerException) { break; }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "PAC server error");
            }
        }
    }

    private async Task HandleRequest(HttpListenerContext context)
    {
        var request = context.Request;
        var response = context.Response;

        try
        {
            var path = request.Url?.AbsolutePath?.ToLower() ?? "";

            switch (path)
            {
                case "/proxy.pac":
                case "/wpad.dat":
                    // 返回 PAC 脚本
                    var pacScript = _pacGenerator.GeneratePacScript();
                    var buffer = Encoding.UTF8.GetBytes(pacScript);
                    response.ContentType = "application/x-ns-proxy-autoconfig";
                    response.ContentLength64 = buffer.Length;
                    response.Headers.Add("Cache-Control", "no-cache, no-store, must-revalidate");
                    await response.OutputStream.WriteAsync(buffer);
                    _logger?.LogDebug("PAC script served to {RemoteIP}", request.RemoteEndPoint);
                    break;

                case "/blocked":
                    // 返回拦截警告页面
                    var blockedHtml = GetBlockedPageHtml();
                    var blockedBuffer = Encoding.UTF8.GetBytes(blockedHtml);
                    response.ContentType = "text/html; charset=utf-8";
                    response.ContentLength64 = blockedBuffer.Length;
                    await response.OutputStream.WriteAsync(blockedBuffer);
                    break;

                case "/status":
                    // 返回服务状态
                    var statusJson = $"{{\"status\":\"running\",\"blocked_domains\":{_pacGenerator.GetBlockedDomains().Count},\"timestamp\":\"{DateTime.Now:O}\"}}";
                    var statusBuffer = Encoding.UTF8.GetBytes(statusJson);
                    response.ContentType = "application/json";
                    response.ContentLength64 = statusBuffer.Length;
                    await response.OutputStream.WriteAsync(statusBuffer);
                    break;

                default:
                    response.StatusCode = 404;
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Request handler error");
            response.StatusCode = 500;
        }
        finally
        {
            response.Close();
        }
    }

    private string GetBlockedPageHtml()
    {
        return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>网站已被拦截</title>
    <style>
        body { font-family: 'Microsoft YaHei', sans-serif; background: #f0f2f5; display: flex; justify-content: center; align-items: center; height: 100vh; margin: 0; }
        .container { background: white; padding: 40px; border-radius: 12px; box-shadow: 0 4px 20px rgba(0,0,0,0.1); text-align: center; max-width: 500px; }
        .icon { font-size: 64px; color: #ff4d4f; margin-bottom: 20px; }
        h1 { color: #333; font-size: 24px; margin-bottom: 10px; }
        p { color: #666; font-size: 16px; line-height: 1.6; }
        .info { background: #fff7e6; border: 1px solid #ffd591; padding: 15px; border-radius: 8px; margin-top: 20px; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='icon'>🚫</div>
        <h1>该网站已被管理员拦截</h1>
        <p>根据教学管理规定，此网站在上课期间禁止访问。</p>
        <div class='info'>
            <p>如有疑问，请联系授课教师或机房管理员。</p>
        </div>
    </div>
</body>
</html>";
    }

    public void Stop()
    {
        _cts?.Cancel();
        _listener?.Stop();
        _listenTask?.Wait(3000);
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
        _listener?.Close();
    }
}
