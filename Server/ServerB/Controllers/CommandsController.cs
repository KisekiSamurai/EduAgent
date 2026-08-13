using EduAgent.Shared.Models;
using EduAgent.Shared.Repositories;
using EduAgent.Shared.Services;
using Microsoft.AspNetCore.Mvc;

namespace ServerB.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommandsController : ControllerBase
{
    private readonly DeviceRepository _repository;
    private readonly RedisService _redis;

    public CommandsController(DeviceRepository repository, RedisService redis)
    {
        _repository = repository;
        _redis = redis;
    }

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] string? macAddress = null, [FromQuery] int limit = 100)
    {
        var logs = await _repository.GetCommandLogsAsync(macAddress, limit);
        return Ok(logs);
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendCommand([FromBody] SendCommandRequest request)
    {
        // 记录命令日志
        var log = new CommandLog
        {
            MacAddress = request.TargetMac,
            CommandType = request.Type,
            Payload = System.Text.Json.JsonSerializer.Serialize(request.Payload),
            Status = "PENDING"
        };
        var logId = await _repository.InsertCommandLogAsync(log);

        // 发布命令到 Redis
        var command = new AgentCommandMessage
        {
            CommandId = logId.ToString(),
            Type = request.Type,
            TargetMac = request.TargetMac,
            Payload = request.Payload
        };
        await _redis.PublishCommandAsync(command);

        return Ok(new { CommandId = logId, Message = "Command sent" });
    }

    [HttpPost("broadcast")]
    public async Task<IActionResult> BroadcastCommand([FromBody] BroadcastCommandRequest request)
    {
        // 记录所有设备的命令日志
        var devices = await _repository.GetAllDevicesAsync();
        foreach (var device in devices)
        {
            var log = new CommandLog
            {
                MacAddress = device.MacAddress,
                CommandType = request.Type,
                Payload = System.Text.Json.JsonSerializer.Serialize(request.Payload),
                Status = "PENDING"
            };
            await _repository.InsertCommandLogAsync(log);
        }

        // 广播命令
        await _redis.PublishCommandAsync(new AgentCommandMessage
        {
            Type = request.Type,
            TargetMac = "ALL",
            Payload = request.Payload
        });

        return Ok(new { Message = $"Command broadcast to {devices.Count()} devices" });
    }

    [HttpPost("kill-process")]
    public async Task<IActionResult> KillProcess([FromBody] KillProcessRequest request)
    {
        return await SendCommand(new SendCommandRequest
        {
            TargetMac = request.MacAddress,
            Type = "KILL_PROCESS",
            Payload = request.ProcessName
        });
    }

    [HttpPost("lock-screen")]
    public async Task<IActionResult> LockScreen([FromBody] SingleDeviceRequest request)
    {
        return await SendCommand(new SendCommandRequest
        {
            TargetMac = request.MacAddress,
            Type = "LOCK_SCREEN",
            Payload = null
        });
    }
}

public class SendCommandRequest
{
    public string TargetMac { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public object? Payload { get; set; }
}

public class BroadcastCommandRequest
{
    public string Type { get; set; } = string.Empty;
    public object? Payload { get; set; }
}

public class KillProcessRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
}

public class SingleDeviceRequest
{
    public string MacAddress { get; set; } = string.Empty;
}
