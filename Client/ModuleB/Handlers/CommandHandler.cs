using System.Diagnostics;
using System.Text.Json;
using EduAgent.Common;
using EduAgent.Common.Models;
using EduAgent.Common.Utils;
using Microsoft.Extensions.Logging;

namespace EduAgent.ModuleB.Handlers;

public class CommandHandler
{
    private readonly ILogger? _logger;

    public CommandHandler(ILogger? logger = null)
    {
        _logger = logger;
    }

    public CommandResponse HandleCommand(AgentCommand command)
    {
        _logger?.LogInformation("Handling command: {Type} - {Id}", command.Type, command.CommandId);

        try
        {
            return command.Type switch
            {
                Constants.CmdUpdateBlacklist => HandleUpdateBlacklist(command),
                Constants.CmdKillProcess => HandleKillProcess(command),
                Constants.CmdExecuteCommand => HandleExecuteCommand(command),
                Constants.CmdGetStatus => HandleGetStatus(command),
                Constants.CmdLockScreen => HandleLockScreen(command),
                _ => new CommandResponse
                {
                    CommandId = command.CommandId,
                    Success = false,
                    Message = $"Unknown command type: {command.Type}"
                }
            };
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Command handler error");
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = false,
                Message = ex.Message
            };
        }
    }

    private CommandResponse HandleUpdateBlacklist(AgentCommand command)
    {
        var payload = JsonSerializer.Deserialize<BlacklistPayload>(command.Payload?.ToString() ?? "{}");
        if (payload == null)
        {
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = false,
                Message = "Invalid payload"
            };
        }

        // 通知 Module A 更新黑名单
        SendToModuleA("UPDATE_BLACKLIST", JsonSerializer.Serialize(payload.Domains));

        return new CommandResponse
        {
            CommandId = command.CommandId,
            Success = true,
            Message = $"Blacklist updated: {payload.Domains.Count} domains"
        };
    }

    private CommandResponse HandleKillProcess(AgentCommand command)
    {
        var processName = command.Payload?.ToString();
        if (string.IsNullOrEmpty(processName))
        {
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = false,
                Message = "Process name is required"
            };
        }

        var killed = 0;
        foreach (var process in Process.GetProcessesByName(processName))
        {
            try
            {
                process.Kill();
                killed++;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Failed to kill process: {Name} ({PID})", processName, process.Id);
            }
        }

        return new CommandResponse
        {
            CommandId = command.CommandId,
            Success = true,
            Message = $"Killed {killed} processes"
        };
    }

    private CommandResponse HandleExecuteCommand(AgentCommand command)
    {
        var cmdLine = command.Payload?.ToString();
        if (string.IsNullOrEmpty(cmdLine))
        {
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = false,
                Message = "Command is required"
            };
        }

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c {cmdLine}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi);
        var output = process?.StandardOutput.ReadToEnd();
        var error = process?.StandardError.ReadToEnd();
        process?.WaitForExit(30000);

        return new CommandResponse
        {
            CommandId = command.CommandId,
            Success = process?.ExitCode == 0,
            Message = process?.ExitCode == 0 ? output : error,
            Data = new { ExitCode = process?.ExitCode, Output = output, Error = error }
        };
    }

    private CommandResponse HandleGetStatus(AgentCommand command)
    {
        var status = new
        {
            Mac = SystemInfo.GetMacAddress(),
            Ip = SystemInfo.GetIpAddress(),
            Hostname = SystemInfo.GetHostname(),
            Os = SystemInfo.GetOsVersion(),
            MemoryMb = SystemInfo.GetMemoryUsageMb(),
            Cpu = SystemInfo.GetCpuUsage(),
            Timestamp = DateTime.Now
        };

        return new CommandResponse
        {
            CommandId = command.CommandId,
            Success = true,
            Data = status
        };
    }

    private CommandResponse HandleLockScreen(AgentCommand command)
    {
        try
        {
            // 使用 Windows API 锁屏
            Process.Start("rundll32.exe", "user32.dll,LockWorkStation");
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = true,
                Message = "Screen locked"
            };
        }
        catch (Exception ex)
        {
            return new CommandResponse
            {
                CommandId = command.CommandId,
                Success = false,
                Message = ex.Message
            };
        }
    }

    private void SendToModuleA(string type, string payload)
    {
        try
        {
            var client = new NamedPipeClient(Constants.NamedPipeName, _logger);
            _ = Task.Run(async () =>
            {
                if (await client.ConnectAsync(3000))
                {
                    await client.SendMessageAsync(type, payload);
                }
                client.Dispose();
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to send to Module A");
        }
    }
}
