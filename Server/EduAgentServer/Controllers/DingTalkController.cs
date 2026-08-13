// EduAgent 钉钉控制器
// 作者: Kiseki

using Microsoft.AspNetCore.Mvc;

namespace EduAgent.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DingTalkController : ControllerBase
{
    private readonly DingTalkService _dingTalkService;
    private readonly RedisService _redis;

    public DingTalkController(DingTalkService dingTalkService, RedisService redis)
    {
        _dingTalkService = dingTalkService;
        _redis = redis;
    }

    [HttpPost("request-unlock")]
    public async Task<IActionResult> RequestUnlock([FromBody] UnlockRequest request)
    {
        var instanceId = await _dingTalkService.CreateApprovalAsync(
            request.MacAddress, request.IpAddress,
            request.Reason ?? "用户申请临时解锁",
            request.UserId ?? "default");

        if (instanceId != null)
        {
            return Ok(new { Success = true, ProcessInstanceId = instanceId });
        }
        return BadRequest(new { Success = false, Message = "提交失败" });
    }
}

public class UnlockRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? UserId { get; set; }
}
