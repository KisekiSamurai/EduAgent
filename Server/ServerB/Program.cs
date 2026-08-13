using EduAgent.Shared.Repositories;
using EduAgent.Shared.Services;
using ServerB.Services;

var builder = WebApplication.CreateBuilder(args);

// 配置为 Windows 服务
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "EduAgent-ServerB";
});

// 添加控制器
builder.Services.AddControllers();

// 注册服务
builder.Services.AddSingleton<RedisService>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:63790,password=eduagent2024";
    var logger = sp.GetRequiredService<ILogger<RedisService>>();
    return new RedisService(connectionString, logger);
});

builder.Services.AddSingleton<DeviceRepository>(sp =>
{
    var connectionString = builder.Configuration.GetConnectionString("MySql") ?? "server=localhost;database=eduagent;user=root;password=eduagent2024";
    var logger = sp.GetRequiredService<ILogger<DeviceRepository>>();
    return new DeviceRepository(connectionString, logger);
});

// 注册钉钉服务
builder.Services.AddSingleton<DingTalkService>();

// 添加 CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 添加 Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// 配置中间件
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.MapControllers();

// 健康检查
app.MapGet("/health", () => Results.Ok("healthy"));

app.Run();
