using EduAgent.Common;
using EduAgent.ModuleA.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduAgent.ModuleA;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);

        // 配置为 Windows 服务
        builder.Services.AddWindowsService(options =>
        {
            options.ServiceName = Constants.ServiceName;
        });

        // 配置日志
        builder.Services.AddLogging(logging =>
        {
            logging.AddConsole();
            logging.AddEventLog(settings =>
            {
                settings.SourceName = Constants.EventLogSource;
                settings.LogName = Constants.EventLogName;
            });
            logging.SetMinimumLevel(LogLevel.Information);
        });

        // 注册服务
        builder.Services.AddHostedService<EduAgentWindowsService>();

        var host = builder.Build();
        await host.RunAsync();
    }
}
