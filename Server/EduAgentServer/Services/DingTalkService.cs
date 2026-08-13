// EduAgent 钉钉服务
// 作者: Kiseki

using System.Text;
using System.Text.Json;

namespace EduAgent.Server;

public class DingTalkService
{
    private readonly ILogger<DingTalkService> _logger;
    private readonly HttpClient _httpClient;
    private readonly string _appKey;
    private readonly string _appSecret;
    private readonly string _agentId;
    private string? _accessToken;

    public DingTalkService(ILogger<DingTalkService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _httpClient = new HttpClient();
        _appKey = configuration["DingTalk:AppKey"] ?? "";
        _appSecret = configuration["DingTalk:AppSecret"] ?? "";
        _agentId = configuration["DingTalk:AgentId"] ?? "";
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        if (_accessToken != null) return _accessToken;

        try
        {
            var url = "https://oapi.dingtalk.com/gettoken";
            var content = new StringContent(
                JsonSerializer.Serialize(new { appkey = _appKey, appsecret = _appSecret }),
                Encoding.UTF8, "application/json");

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
            _logger.LogError(ex, "Failed to get DingTalk access token");
        }
        return null;
    }

    public async Task<string?> CreateApprovalAsync(string macAddress, string ipAddress, string reason, string userId)
    {
        try
        {
            var token = await GetAccessTokenAsync();
            if (token == null) return null;

            var requestBody = new
            {
                process_code = "PROC-UNLOCK-001",
                originator_user_id = userId,
                dept_id = -1,
                form_component_values = new[]
                {
                    new { control = "TextField", value = macAddress, key = "mac_address" },
                    new { control = "TextField", value = ipAddress, key = "ip_address" },
                    new { control = "TextField", value = reason, key = "reason" },
                    new { control = "DateTimeField", value = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), key = "request_time" }
                }
            };

            var url = $"https://oapi.dingtalk.com/topapi/processinstance/create?access_token={token}";
            var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(url, content);
            var result = await response.Content.ReadAsStringAsync();
            var json = JsonSerializer.Deserialize<JsonElement>(result);

            if (json.TryGetProperty("process_instance_id", out var instanceId))
            {
                return instanceId.GetString();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create DingTalk approval");
        }
        return null;
    }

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
                    markdown = new { title, text = content }
                }
            };

            var httpContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            await _httpClient.PostAsync(url, httpContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send DingTalk notification");
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
