// EduAgent 命令控制器
// 作者: Kiseki

using Microsoft.AspNetCore.Mvc;

namespace EduAgent.Server.Controllers;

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
    public async Task<IActionResult> GetLogs([FromQuery] int limit = 100)
    {
        var logs = await _repository.GetCommandLogsAsync(limit);
        return Ok(logs);
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendCommand([FromBody] SendCommandRequest request)
    {
        var log = new CommandLog
        {
            MacAddress = request.TargetMac,
            CommandType = request.Type,
            Payload = System.Text.Json.JsonSerializer.Serialize(request.Payload),
            Status = "PENDING"
        };
        var logId = await _repository.InsertCommandLogAsync(log);

        await _redis.PublishCommandAsync(new
        {
            CommandId = logId.ToString(),
            Type = request.Type,
            TargetMac = request.TargetMac,
            Payload = request.Payload
        });

        return Ok(new { CommandId = logId });
    }

    [HttpPost("lock-screen")]
    public async Task<IActionResult> LockScreen([FromBody] SingleDeviceRequest request)
    {
        return await SendCommand(new SendCommandRequest
        {
            TargetMac = request.MacAddress,
            Type = "LOCK_SCREEN"
        });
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
}

public class SendCommandRequest
{
    public string TargetMac { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public object? Payload { get; set; }
}

public class SingleDeviceRequest
{
    public string MacAddress { get; set; } = string.Empty;
}

public class KillProcessRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
}
