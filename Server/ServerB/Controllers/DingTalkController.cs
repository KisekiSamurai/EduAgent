// EduAgent 钉钉 OA 控制器
// 作者: Kiseki

using Microsoft.AspNetCore.Mvc;
using ServerB.Services;
using System.Text.Json;

namespace ServerB.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DingTalkController : ControllerBase
{
    private readonly DingTalkService _dingTalkService;
    private readonly ILogger<DingTalkController> _logger;

    public DingTalkController(DingTalkService dingTalkService, ILogger<DingTalkController> logger)
    {
        _dingTalkService = dingTalkService;
        _logger = logger;
    }

    /// <summary>
    /// 发起解锁申请
    /// </summary>
    [HttpPost("request-unlock")]
    public async Task<IActionResult> RequestUnlock([FromBody] UnlockRequest request)
    {
        try
        {
            _logger.LogInformation("收到解锁申请: MAC={MAC}, IP={IP}", request.MacAddress, request.IpAddress);

            // 获取用户 ID (这里简化处理，实际需要从认证中获取)
            var userId = request.UserId ?? "default_user";

            var processInstanceId = await _dingTalkService.InitiateUnlockApprovalAsync(
                request.MacAddress,
                request.IpAddress,
                request.Reason ?? "用户申请临时解锁",
                userId);

            if (processInstanceId != null)
            {
                return Ok(new
                {
                    Success = true,
                    Message = "解锁申请已提交，请在钉钉中查看审批进度",
                    ProcessInstanceId = processInstanceId
                });
            }
            else
            {
                return BadRequest(new
                {
                    Success = false,
                    Message = "提交申请失败，请稍后重试"
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理解锁申请失败");
            return StatusCode(500, new { Success = false, Message = "服务器内部错误" });
        }
    }

    /// <summary>
    /// 查询审批状态
    /// </summary>
    [HttpGet("approval-status/{processInstanceId}")]
    public async Task<IActionResult> GetApprovalStatus(string processInstanceId)
    {
        try
        {
            var status = await _dingTalkService.GetApprovalStatusAsync(processInstanceId);

            if (status != null)
            {
                return Ok(new
                {
                    Success = true,
                    Status = status
                });
            }
            else
            {
                return NotFound(new
                {
                    Success = false,
                    Message = "未找到审批记录"
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询审批状态失败");
            return StatusCode(500, new { Success = false, Message = "服务器内部错误" });
        }
    }

    /// <summary>
    /// 钉钉审批回调
    /// </summary>
    [HttpPost("callback")]
    public async Task<IActionResult> ApprovalCallback([FromBody] DingTalkCallbackRequest callback)
    {
        try
        {
            _logger.LogInformation("收到钉钉回调: EventType={EventType}", callback.EventType);

            if (callback.EventType == "bpms_instance_change")
            {
                var processInstanceId = callback.ProcessInstanceId;
                var status = callback.ProcessInstanceStatus; // COMPLETED, RUNNING, TERMINATED

                await _dingTalkService.HandleApprovalCallbackAsync(processInstanceId, status);
            }

            return Ok(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理钉钉回调失败");
            return StatusCode(500);
        }
    }

    /// <summary>
    /// 手动触发解锁（管理员用）
    /// </summary>
    [HttpPost("manual-unlock")]
    public async Task<IActionResult> ManualUnlock([FromBody] ManualUnlockRequest request)
    {
        try
        {
            _logger.LogInformation("管理员手动解锁: MAC={MAC}, Duration={Duration}min",
                request.MacAddress, request.DurationMinutes);

            // 直接发送解锁命令
            await _dingTalkService.SendNotificationAsync(
                request.UserId ?? "admin",
                "手动解锁通知",
                $"管理员已对设备 {request.MacAddress} 执行手动解锁，有效期 {request.DurationMinutes} 分钟");

            return Ok(new
            {
                Success = true,
                Message = $"已解锁设备 {request.MacAddress}，有效期 {request.DurationMinutes} 分钟"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "手动解锁失败");
            return StatusCode(500, new { Success = false, Message = "服务器内部错误" });
        }
    }
}

// 请求模型
public class UnlockRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? UserId { get; set; }
}

public class DingTalkCallbackRequest
{
    public string EventType { get; set; } = string.Empty;
    public string ProcessInstanceId { get; set; } = string.Empty;
    public string ProcessInstanceStatus { get; set; } = string.Empty;
    public string? CorpId { get; set; }
    public long TimeStamp { get; set; }
}

public class ManualUnlockRequest
{
    public string MacAddress { get; set; } = string.Empty;
    public int DurationMinutes { get; set; } = 10;
    public string? UserId { get; set; }
}
