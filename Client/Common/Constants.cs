namespace EduAgent.Common;

public static class Constants
{
    // 服务名称
    public const string ServiceName = "EduAgentService";
    public const string ServiceDisplayName = "EduAgent Terminal Management Service";
    public const string ServiceDescription = "EduAgent terminal management and control service";

    // 命名管道
    public const string NamedPipeName = "EduAgent_Pipe";

    // PAC 服务端口
    public const int PacServicePort = 49999;

    // 注册表路径
    public const string InternetSettingsPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    public const string DoHChromePath = @"SOFTWARE\Policies\Google\Chrome";
    public const string DoHEdgePath = @"SOFTWARE\Policies\Microsoft\Edge";

    // 事件日志
    public const string EventLogSource = "EduAgent";
    public const string EventLogName = "EduAgentLog";

    // 命令类型
    public const string CmdUpdateBlacklist = "UPDATE_BLACKLIST";
    public const string CmdUpdatePac = "UPDATE_PAC";
    public const string CmdKillProcess = "KILL_PROCESS";
    public const string CmdExecuteCommand = "EXECUTE_CMD";
    public const string CmdGetStatus = "GET_STATUS";
    public const string CmdScreenshot = "SCREENSHOT";
    public const string CmdLockScreen = "LOCK_SCREEN";

    // 心跳间隔（秒）
    public const int HeartbeatIntervalSeconds = 30;

    // WebSocket
    public const string WebSocketUrl = "ws://127.0.0.1:5000/ws";
    public const int ReconnectDelayMs = 5000;
    public const int MaxReconnectAttempts = 100;
}
