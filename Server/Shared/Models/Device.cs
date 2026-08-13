namespace EduAgent.Shared.Models;

public class Device
{
    public string MacAddress { get; set; } = string.Empty;
    public string LocationCode { get; set; } = string.Empty;
    public string LastIp { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public DateTime LastSyncAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsOnline { get; set; }
}

public class BlacklistRule
{
    public int RuleId { get; set; }
    public string DomainKeyword { get; set; } = string.Empty;
    public string TargetScope { get; set; } = "GLOBAL";
    public int Status { get; set; } = 1;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class CommandLog
{
    public long LogId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string CommandType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Status { get; set; } = "PENDING";
    public string? Response { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExecutedAt { get; set; }
}

public class AgentCommandMessage
{
    public string CommandId { get; set; } = Guid.NewGuid().ToString();
    public string Type { get; set; } = string.Empty;
    public string TargetMac { get; set; } = string.Empty;
    public object? Payload { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class HeartbeatMessage
{
    public string MacAddress { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string Hostname { get; set; } = string.Empty;
    public string OsVersion { get; set; } = string.Empty;
    public long MemoryUsageMb { get; set; }
    public double CpuUsage { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
