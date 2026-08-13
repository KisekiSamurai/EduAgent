using EduAgent.Shared.Services;
using ServerA;

var builder = WebApplication.CreateBuilder(args);

// 配置为 Windows 服务
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "EduAgent-ServerA";
});

// 注册服务
builder.Services.AddSingleton<RedisService>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:63790,password=eduagent2024";
    var logger = sp.GetRequiredService<ILogger<RedisService>>();
    return new RedisService(connectionString, logger);
});

builder.Services.AddSingleton<WebSocketHandler>();

var app = builder.Build();

// WebSocket 端点
app.UseWebSockets();

app.Map("/ws", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var mac = context.Request.Query["mac"].FirstOrDefault() ?? "unknown";
        var socket = await context.WebSockets.AcceptWebSocketAsync();
        var handler = context.RequestServices.GetRequiredService<WebSocketHandler>();
        await handler.HandleWebSocketAsync(socket, mac);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

// 状态端点
app.MapGet("/status", (WebSocketHandler handler) =>
{
    return new
    {
        Status = "running",
        Connections = handler.GetConnectionCount(),
        ConnectedMacs = handler.GetConnectedMacs(),
        Timestamp = DateTime.Now
    };
});

// 健康检查
app.MapGet("/health", () => Results.Ok("healthy"));

app.Run();
