using EduAgent.Common;
using EduAgent.Common.Models;
using EduAgent.Common.Utils;
using EduAgent.ModuleB.Handlers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace EduAgent.ModuleB.Services;

public class ModuleBWorker : BackgroundService
{
    private readonly ILogger<ModuleBWorker> _logger;
    private readonly CommandHandler _commandHandler;
    private readonly NamedPipeClient _pipeClient;

    public ModuleBWorker(ILogger<ModuleBWorker> logger)
    {
        _logger = logger;
        _commandHandler = new CommandHandler(logger);
        _pipeClient = new NamedPipeClient(Constants.NamedPipeName, logger);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Module B starting...");

        try
        {
            // 1. 保护进程不被终止
            SecurityHelper.ProtectProcessFromKill();
            _logger.LogInformation("Process protection enabled");

            // 2. 连接到 Module A
            await ConnectToModuleA(stoppingToken);

            // 3. 监听命令
            await ListenForCommands(stoppingToken);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Module B fatal error");
        }
    }

    private async Task ConnectToModuleA(CancellationToken ct)
    {
        var connected = false;
        while (!connected && !ct.IsCancellationRequested)
        {
            connected = await _pipeClient.ConnectAsync(5000);
            if (!connected)
            {
                _logger.LogWarning("Failed to connect to Module A, retrying...");
                await Task.Delay(2000, ct);
            }
        }
        _logger.LogInformation("Connected to Module A");
    }

    private async Task ListenForCommands(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var message = await _pipeClient.ReadMessageAsync(ct);
                if (message == null)
                {
                    _logger.LogWarning("Connection lost, reconnecting...");
                    await ConnectToModuleA(ct);
                    continue;
                }

                ProcessMessage(message);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error listening for commands");
                await Task.Delay(1000, ct);
            }
        }
    }

    private void ProcessMessage(string message)
    {
        try
        {
            var parts = message.Split('|', 2);
            if (parts.Length != 2) return;

            var type = parts[0];
            var payload = parts[1];

            _logger?.LogDebug("Received message: {Type}", type);

            switch (type)
            {
                case "COMMAND":
                    var command = JsonSerializer.Deserialize<AgentCommand>(payload);
                    if (command != null)
                    {
                        var response = _commandHandler.HandleCommand(command);
                        SendResponse(response);
                    }
                    break;

                case "UPDATE_BLACKLIST":
                    // Module B 可以直接处理黑名单更新
                    var domains = JsonSerializer.Deserialize<List<string>>(payload);
                    _logger?.LogInformation("Blacklist update received: {Count} domains", domains?.Count);
                    break;

                case "STATUS_RESPONSE":
                    _logger?.LogDebug("Status response received");
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to process message");
        }
    }

    private void SendResponse(CommandResponse response)
    {
        try
        {
            var json = JsonSerializer.Serialize(response);
            _ = _pipeClient.SendMessageAsync("RESPONSE", json);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to send response");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Module B stopping...");
        _pipeClient.Dispose();
        await base.StopAsync(cancellationToken);
    }
}
