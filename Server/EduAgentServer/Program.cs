// EduAgent Server - 统一服务端
// 作者: Kiseki
// 包含: WebSocket网关 + 管理后台 + 网络发现 + Web UI

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Dapper;
using EduAgent.Server;
using WsManager = EduAgent.Server.WebSocketManager;

var builder = WebApplication.CreateBuilder(args);

// 配置为 Windows 服务
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "EduAgent-Server";
});

// 配置端口
builder.WebHost.UseUrls("http://0.0.0.0:5000");

// 添加服务
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});
builder.Services.AddSwaggerGen();

// 注册单例服务
builder.Services.AddSingleton<RedisService>();
builder.Services.AddSingleton<DeviceRepository>();
builder.Services.AddSingleton<WsManager>();
builder.Services.AddSingleton<NetworkDiscovery>();
builder.Services.AddSingleton<DingTalkService>();

var app = builder.Build();

// 初始化服务
var redis = app.Services.GetRequiredService<RedisService>();
var wsManager = app.Services.GetRequiredService<WsManager>();
var discovery = app.Services.GetRequiredService<NetworkDiscovery>();

// 订阅 Redis 命令频道
await redis.SubscribeToCommandsAsync(async message =>
{
    await wsManager.BroadcastAsync(message);
});

// 启动网络发现
discovery.StartDiscovery();

// 配置中间件
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();
app.UseWebSockets();
app.UseRouting();

// WebSocket 端点
app.Map("/ws", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var mac = context.Request.Query["mac"].FirstOrDefault() ?? "unknown";
        var socket = await context.WebSockets.AcceptWebSocketAsync();
        await wsManager.HandleConnectionAsync(socket, mac);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

// API 端点
app.MapControllers();

// 状态端点
app.MapGet("/health", () => Results.Ok(new
{
    Status = "healthy",
    Version = "1.0.0",
    Author = "Kiseki",
    Timestamp = DateTime.Now
}));

app.MapGet("/api/status", (WsManager ws, NetworkDiscovery disc) =>
{
    return new
    {
        Server = "running",
        Connections = ws.GetConnectionCount(),
        ConnectedMacs = ws.GetConnectedMacs(),
        DiscoveredDevices = disc.GetDiscoveredDevices().Count,
        Timestamp = DateTime.Now
    };
});

// 启动应用
app.Run();
