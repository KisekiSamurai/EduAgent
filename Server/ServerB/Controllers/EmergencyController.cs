// EduAgent 紧急脱控控制器
// 作者: Kiseki

using EduAgent.Shared.Repositories;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ServerB.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EmergencyController : ControllerBase
{
    private readonly DeviceRepository _repository;
    private readonly ILogger<EmergencyController> _logger;

    public EmergencyController(DeviceRepository repository, ILogger<EmergencyController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// 记录紧急脱控事件
    /// </summary>
    [HttpPost("log")]
    public async Task<IActionResult> LogEmergency([FromBody] EmergencyLogRequest request)
    {
        try
        {
            _logger.LogWarning("紧急脱控事件: MAC={MAC}, IP={IP}", request.MacAddress, request.IpAddress);

            // 记录到数据库
            // TODO: 添加 emergency_escapes 表的写入

            // 通知管理员
            // TODO: 发送钉钉通知

            return Ok(new { Success = true, Message = "已记录" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "记录紧急脱控失败");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// 获取紧急脱控记录
    /// </summary>
    [HttpGet("logs")]
    public async Task<IActionResult> GetEmergencyLogs([FromQuery] int limit = 100)
    {
        try
        {
            // TODO: 从数据库读取
            return Ok(new List<object>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取紧急脱控记录失败");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// 云端下发密码
    /// </summary>
    [HttpPost("set-password")]
    public async Task<IActionResult> SetPassword([FromBody] SetPasswordRequest request)
    {
        try
        {
            _logger.LogInformation("云端下发密码更新: MAC={MAC}", request.MacAddress);

            // 通过 WebSocket 通知客户端更新密码
            // TODO: 实现密码下发

            return Ok(new { Success = true, Message = "密码已下发" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下发密码失败");
            return StatusCode(500);
        }
    }
}

public class EmergencyLogRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string? Reason { get; set; }
}

public class SetPasswordRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
}
