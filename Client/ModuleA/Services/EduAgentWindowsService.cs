using System.Diagnostics;
using EduAgent.Common;
using EduAgent.Common.Utils;
using EduAgent.PacEngine;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduAgent.ModuleA.Services;

public class EduAgentWindowsService : BackgroundService
{
    private readonly ILogger<EduAgentWindowsService> _logger;
    private readonly NamedPipeServer _pipeServer;
    private readonly ProxyHijackManager _proxyManager;
    private Process? _moduleBProcess;
    private CancellationTokenSource? _watchdogCts;
    private string _macAddress = string.Empty;

    public EduAgentWindowsService(ILogger<EduAgentWindowsService> logger)
    {
        _logger = logger;
        _pipeServer = new NamedPipeServer(Constants.NamedPipeName, logger);
        _proxyManager = new ProxyHijackManager(logger);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EduAgent Service starting...");

        try
        {
            // 1. 获取本机 MAC 地址
            _macAddress = SystemInfo.GetMacAddress();
            _logger.LogInformation("MAC Address: {MAC}", _macAddress);

            // 2. 配置服务自保
            ConfigureServiceProtection();

            // 3. 初始化 PAC 代理劫持
            _proxyManager.Initialize();

            // 4. 启动命名管道服务器
            _pipeServer.OnMessageReceived += HandleModuleBMessage;
            _pipeServer.Start();

            // 5. 启动 Module B 看门狗
            _watchdogCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            _ = Task.Run(() => WatchdogLoop(_watchdogCts.Token), stoppingToken);

            // 6. 启动心跳循环
            await HeartbeatLoop(stoppingToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Service fatal error");
        }
        finally
        {
            _proxyManager.Restore();
            _pipeServer.Stop();
            KillModuleB();
        }
    }

    private void ConfigureServiceProtection()
    {
        try
        {
            // 设置服务不可停止
            // CanStop = false 需要在 ServiceBase 中设置

            // 锁死服务 ACL
            SecurityHelper.LockServiceAcl(Constants.ServiceName);

            // 配置无限复活
            ConfigureServiceRecovery();

            _logger.LogInformation("Service protection configured");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to configure service protection");
        }
    }

    private void ConfigureServiceRecovery()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "sc.exe",
                Arguments = $"failure {Constants.ServiceName} reset= 0 actions= restart/1000/restart/1000/restart/1000",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            process?.WaitForExit(5000);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to configure service recovery");
        }
    }

    private async Task WatchdogLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (_moduleBProcess == null || _moduleBProcess.HasExited)
                {
                    _logger.LogWarning("Module B not running, starting...");
                    StartModuleB();
                }

                await Task.Delay(2000, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Watchdog error");
                await Task.Delay(5000, ct);
            }
        }
    }

    private void StartModuleB()
    {
        try
        {
            var moduleBPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ModuleB.exe");
            if (!File.Exists(moduleBPath))
            {
                _logger.LogError("ModuleB.exe not found at {Path}", moduleBPath);
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = moduleBPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            _moduleBProcess = Process.Start(psi);
            _logger.LogInformation("Module B started, PID: {PID}", _moduleBProcess?.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start Module B");
        }
    }

    private void KillModuleB()
    {
        try
        {
            if (_moduleBProcess != null && !_moduleBProcess.HasExited)
            {
                _moduleBProcess.Kill();
                _moduleBProcess.Dispose();
                _moduleBProcess = null;
            }
        }
        catch { }
    }

    private void HandleModuleBMessage(string type, string payload)
    {
        _logger.LogDebug("Message from Module B: {Type}", type);

        switch (type)
        {
            case "UPDATE_BLACKLIST":
                var domains = System.Text.Json.JsonSerializer.Deserialize<List<string>>(payload);
                if (domains != null)
                {
                    _proxyManager.UpdateBlacklist(domains);
                }
                break;

            case "ADD_DOMAIN":
                _proxyManager.AddBlockedDomain(payload);
                break;

            case "REMOVE_DOMAIN":
                _proxyManager.RemoveBlockedDomain(payload);
                break;

            case "STATUS_REQUEST":
                var status = new
                {
                    Mac = _macAddress,
                    BlockedDomains = _proxyManager.GetBlockedDomains().Count,
                    ModuleBRunning = _moduleBProcess != null && !_moduleBProcess.HasExited,
                    Timestamp = DateTime.Now
                };
                // 发送状态回 Module B
                _ = _pipeServer.SendMessageAsync("STATUS_RESPONSE",
                    System.Text.Json.JsonSerializer.Serialize(status));
                break;
        }
    }

    private async Task HeartbeatLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var heartbeat = new HeartbeatData
                {
                    MacAddress = _macAddress,
                    IpAddress = SystemInfo.GetIpAddress(),
                    Hostname = SystemInfo.GetHostname(),
                    OsVersion = SystemInfo.GetOsVersion(),
                    MemoryUsageMb = SystemInfo.GetMemoryUsageMb(),
                    CpuUsage = SystemInfo.GetCpuUsage(),
                    Timestamp = DateTime.UtcNow
                };

                // TODO: 发送到 Server A via WebSocket
                _logger.LogDebug("Heartbeat sent");

                await Task.Delay(Constants.HeartbeatIntervalSeconds * 1000, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Heartbeat error");
                await Task.Delay(5000, ct);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("EduAgent Service stopping...");
        _watchdogCts?.Cancel();
        await base.StopAsync(cancellationToken);
    }
}
