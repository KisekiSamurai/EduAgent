namespace EduAgent.Common.Models;

public class AgentCommand
{
    public string CommandId { get; set; } = Guid.NewGuid().ToString();
    public string Type { get; set; } = string.Empty;
    public string TargetMac { get; set; } = string.Empty;
    public object? Payload { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class CommandResponse
{
    public string CommandId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? Message { get; set; }
    public object? Data { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class HeartbeatData
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public long MemoryUsageMb { get; set; }
    public double CpuUsage { get; set; }
    public List<string> RunningProcesses { get; set; } = new();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class BlacklistPayload
{
    public List<string> Domains { get; set; } = new();
    public string RedirectUrl { get; set; } = string.Empty;
}

public class UpdatePacPayload
{
    public List<string> BlockedDomains { get; set; } = new();
    public string RedirectTarget { get; set; } = "PROXY 127.0.0.1:49999";
}
