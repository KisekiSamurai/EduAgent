using EduAgent.ModuleB.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduAgent.ModuleB;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // 配置日志
        builder.Services.AddLogging(logging =>
        {
            logging.AddConsole();
            logging.SetMinimumLevel(LogLevel.Information);
        });

        // 注册服务
        builder.Services.AddHostedService<ModuleBWorker>();

        var host = builder.Build();
        await host.RunAsync();
    }
}
