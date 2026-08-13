// EduAgent API 服务
// 作者: Kiseki

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace EduAgent.ManagementPanel;

public class DeviceInfo
{
    public string MacAddress { get; set; } = "";
    public string LastIp { get; set; } = "";
    public string Hostname { get; set; } = "";
    public string OsVersion { get; set; } = "";
    public bool IsOnline { get; set; }
    public string LastSyncAt { get; set; } = "";
}

public class DiscoveredDevice
{
    public string MacAddress { get; set; } = "";
    public string IpAddress { get; set; } = "";
    public string Hostname { get; set; } = "";
    public bool IsEduAgentClient { get; set; }
    public string DiscoveredAt { get; set; } = "";
}

public class BlacklistRule
{
    public int RuleId { get; set; }
    public string DomainKeyword { get; set; } = "";
    public string TargetScope { get; set; } = "GLOBAL";
    public int Status { get; set; } = 1;
    public bool IsActive => Status == 1;
}

public class CommandLog
{
    public long LogId { get; set; }
    public string MacAddress { get; set; } = "";
    public string CommandType { get; set; } = "";
    public string Payload { get; set; } = "";
    public string Status { get; set; } = "PENDING";
    public string? Response { get; set; }
    public string CreatedAt { get; set; } = "";
    public bool IsSuccess => Status == "SUCCESS";
    public bool IsFailed => Status == "FAILED";
}

public class ApiService : IDisposable
{
    private readonly HttpClient _http;
    private string _baseUrl = "http://localhost:5000";

    public bool IsConnected { get; private set; }
    public List<DeviceInfo> Devices { get; private set; } = new();
    public List<DiscoveredDevice> DiscoveredDevices { get; private set; } = new();
    public List<BlacklistRule> BlacklistRules { get; private set; } = new();
    public List<CommandLog> CommandLogs { get; private set; } = new();

    public ApiService()
    {
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
    }

    public void SetBaseUrl(string url)
    {
        _baseUrl = url.TrimEnd('/');
    }

    public async Task<bool> CheckConnectionAsync()
    {
        try
        {
            var response = await _http.GetAsync($"{_baseUrl}/health");
            IsConnected = response.IsSuccessStatusCode;
        }
        catch
        {
            IsConnected = false;
        }
        return IsConnected;
    }

    public async Task<List<DeviceInfo>> FetchDevicesAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{_baseUrl}/api/devices");
            Devices = JsonSerializer.Deserialize<List<DeviceInfo>>(json) ?? new();
        }
        catch { }
        return Devices;
    }

    public async Task<List<DiscoveredDevice>> FetchDiscoveredDevicesAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{_baseUrl}/api/devices/discovered");
            DiscoveredDevices = JsonSerializer.Deserialize<List<DiscoveredDevice>>(json) ?? new();
        }
        catch { }
        return DiscoveredDevices;
    }

    public async Task<List<BlacklistRule>> FetchBlacklistAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{_baseUrl}/api/blacklist");
            BlacklistRules = JsonSerializer.Deserialize<List<BlacklistRule>>(json) ?? new();
        }
        catch { }
        return BlacklistRules;
    }

    public async Task<List<CommandLog>> FetchCommandLogsAsync()
    {
        try
        {
            var json = await _http.GetStringAsync($"{_baseUrl}/api/commands/logs");
            CommandLogs = JsonSerializer.Deserialize<List<CommandLog>>(json) ?? new();
        }
        catch { }
        return CommandLogs;
    }

    public async Task<bool> AddBlacklistRuleAsync(string domain)
    {
        try
        {
            var content = new StringContent(
                JsonSerializer.Serialize(new { domainKeyword = domain, targetScope = "GLOBAL", status = 1 }),
                Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/blacklist", content);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> DeleteBlacklistRuleAsync(int ruleId)
    {
        try
        {
            var response = await _http.DeleteAsync($"{_baseUrl}/api/blacklist/{ruleId}");
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> SendCommandAsync(string macAddress, string commandType, string payload = "")
    {
        try
        {
            var content = new StringContent(
                JsonSerializer.Serialize(new { macAddress, commandType, payload }),
                Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/commands/send", content);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> BroadcastCommandAsync(string commandType, string payload = "")
    {
        try
        {
            var content = new StringContent(
                JsonSerializer.Serialize(new { commandType, payload }),
                Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/commands/broadcast", content);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> LockScreenAsync(string macAddress)
    {
        try
        {
            var content = new StringContent("{}", Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/commands/lock-screen/{macAddress}", content);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public async Task<bool> BroadcastLockScreenAsync()
    {
        try
        {
            var content = new StringContent("{}", Encoding.UTF8, "application/json");
            var response = await _http.PostAsync($"{_baseUrl}/api/commands/lock-screen", content);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    public void Dispose()
    {
        _http?.Dispose();
    }
}
