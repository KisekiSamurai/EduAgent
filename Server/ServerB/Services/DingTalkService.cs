// EduAgent 钉钉 OA 审批服务
// 作者: Kiseki

using System.Net.Http;
using System.Text;
using System.Text.Json;
using EduAgent.Shared.Repositories;
using EduAgent.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ServerB.Services;

public class DingTalkService
{
    private readonly ILogger<DingTalkService> _logger;
    private readonly DeviceRepository _repository;
    private readonly RedisService _redis;
    private readonly HttpClient _httpClient;
    private readonly string _appKey;
    private readonly string _appSecret;
    private readonly string _agentId;
    private readonly string _processCode;
    private string? _accessToken;

    public DingTalkService(
        ILogger<DingTalkService> logger,
        DeviceRepository repository,
        RedisService redis,
        IConfiguration configuration)
    {
        _logger = logger;
        _repository = repository;
        _redis = redis;
        _httpClient = new HttpClient();

        _appKey = configuration["DingTalk:AppKey"] ?? "";
        _appSecret = configuration["DingTalk:AppSecret"] ?? "";
        _agentId = configuration["DingTalk:AgentId"] ?? "";
        _processCode = configuration["DingTalk:ProcessCode"] ?? "PROC-UNLOCK-001";
    }

    /// <summary>
    /// 获取钉钉访问令牌
    /// </summary>
    private async Task<string?> GetAccessTokenAsync()
    {
        if (_accessToken != null) return _accessToken;

        try
        {
            var url = "https://oapi.dingtalk.com/gettoken";
            var content = new StringContent(
                JsonSerializer.Serialize(new { appkey = _appKey, appsecret = _appSecret }),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(url, content);
            var result = await response.Content.ReadAsStringAsync();
            var json = JsonSerializer.Deserialize<JsonElement>(result);

            if (json.TryGetProperty("access_token", out var token))
            {
                _accessToken = token.GetString();
                return _accessToken;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取钉钉访问令牌失败");
        }

        return null;
    }

    /// <summary>
    /// 发起解锁审批
    /// </summary>
    public async Task<string?> InitiateUnlockApprovalAsync(string macAddress, string ipAddress, string reason, string userId)
    {
        try
        {
            var token = await GetAccessTokenAsync();
            if (token == null)
            {
                _logger.LogError("无法获取钉钉访问令牌");
                return null;
            }

            // 构建审批表单
            var formFields = new List<object>
            {
                new { control = "TextField", value = macAddress, key = "mac_address" },
                new { control = "TextField", value = ipAddress, key = "ip_address" },
                new { control = "TextField", value = reason, key = "reason" },
                new { control = "DateTimeField", value = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), key = "request_time" }
            };

            var requestBody = new
            {
                process_code = _processCode,
                originator_user_id = userId,
                dept_id = -1,
                form_component_values = formFields
            };

            var url = $"https://oapi.dingtalk.com/topapi/processinstance/create?access_token={token}";
            var content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(url, content);
            var result = await response.Content.ReadAsStringAsync();
            var json = JsonSerializer.Deserialize<JsonElement>(result);

            if (json.TryGetProperty("process_instance_id", out var instanceId))
            {
                var processInstanceId = instanceId.GetString();
                _logger.LogInformation("解锁审批已发起: {InstanceId}, MAC: {MAC}", processInstanceId, macAddress);

                // 记录审批信息到 Redis
                await _redis.SetAgentStatusAsync($"unlock_request:{macAddress}", new
                {
                    ProcessInstanceId = processInstanceId,
                    MacAddress = macAddress,
                    IpAddress = ipAddress,
                    Reason = reason,
                    RequestTime = DateTime.UtcNow,
                    Status = "PENDING"
                });

                return processInstanceId;
            }
            else
            {
                _logger.LogError("创建审批实例失败: {Result}", result);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发起解锁审批失败");
        }

        return null;
    }

    /// <summary>
    /// 查询审批状态
    /// </summary>
    public async Task<string?> GetApprovalStatusAsync(string processInstanceId)
    {
        try
        {
            var token = await GetAccessTokenAsync();
            if (token == null) return null;

            var url = $"https://oapi.dingtalk.com/topapi/processinstance/get?access_token={token}";
            var content = new StringContent(
                JsonSerializer.Serialize(new { process_instance_id = processInstanceId }),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(url, content);
            var result = await response.Content.ReadAsStringAsync();
            var json = JsonSerializer.Deserialize<JsonElement>(result);

            if (json.TryGetProperty("process_instance", out var instance))
            {
                if (instance.TryGetProperty("status", out var status))
                {
                    return status.GetString(); // COMPLETED, RUNNING, TERMINATED
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "查询审批状态失败");
        }

        return null;
    }

    /// <summary>
    /// 处理审批回调
    /// </summary>
    public async Task HandleApprovalCallbackAsync(string processInstanceId, string status)
    {
        try
        {
            _logger.LogInformation("收到审批回调: {InstanceId}, Status: {Status}", processInstanceId, status);

            if (status == "COMPLETED")
            {
                // 审批通过，执行解锁
                await ExecuteUnlockAsync(processInstanceId);
            }
            else if (status == "TERMINATED")
            {
                // 审批拒绝
                _logger.LogInformation("解锁审批被拒绝: {InstanceId}", processInstanceId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "处理审批回调失败");
        }
    }

    /// <summary>
    /// 执行解锁操作
    /// </summary>
    private async Task ExecuteUnlockAsync(string processInstanceId)
    {
        try
        {
            // 从 Redis 获取请求信息
            // 这里简化处理，实际需要存储请求信息与审批实例的映射

            // 临时解除黑名单限制（10分钟）
            var unlockDuration = TimeSpan.FromMinutes(10);

            // 发布解锁命令到所有终端
            await _redis.PublishCommandAsync(new
            {
                Type = "TEMP_UNLOCK",
                ProcessInstanceId = processInstanceId,
                DurationMinutes = 10,
                Timestamp = DateTime.UtcNow
            });

            _logger.LogInformation("解锁命令已发布，有效期: {Duration}", unlockDuration);

            // 设置定时恢复
            _ = Task.Delay(unlockDuration).ContinueWith(async _ =>
            {
                await _redis.PublishCommandAsync(new
                {
                    Type = "RESTORE_BLACKLIST",
                    ProcessInstanceId = processInstanceId,
                    Timestamp = DateTime.UtcNow
                });
                _logger.LogInformation("黑名单已恢复: {InstanceId}", processInstanceId);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "执行解锁失败");
        }
    }

    /// <summary>
    /// 发送钉钉消息通知
    /// </summary>
    public async Task SendNotificationAsync(string userId, string title, string content)
    {
        try
        {
            var token = await GetAccessTokenAsync();
            if (token == null) return;

            var url = $"https://oapi.dingtalk.com/topapi/message/corpconversation/asyncsend_v2?access_token={token}";

            var requestBody = new
            {
                agent_id = _agentId,
                userid_list = userId,
                msg = new
                {
                    msgtype = "markdown",
                    markdown = new
                    {
                        title = title,
                        text = content
                    }
                }
            };

            var httpContent = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            await _httpClient.PostAsync(url, httpContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "发送钉钉通知失败");
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
