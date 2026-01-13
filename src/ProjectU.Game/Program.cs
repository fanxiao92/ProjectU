using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using ProjectU.Game.Commands;
using ProjectU.Game.Services;
using ProjectU.Shared.Logging;
using Serilog;

namespace ProjectU.Game;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Game - Console Client";

        // 生成全局 SessionId（Game 实例级别）
        var sessionId = $"GameInstance_{Guid.NewGuid().ToString()[..8]}";

        // 配置 Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("LoggingConfig.json", optional: false, reloadOnChange: true)
                .Build())
            .Enrich.FromLogContext()
            .Enrich.WithProperty("SessionId", sessionId)
            .CreateLogger();

        try
        {
            Log.Information("Starting ProjectU.Game Console Client...");
            Log.Information("SessionId: {SessionId}", sessionId);

            var host = Host.CreateDefaultBuilder(args)
                .UseSerilog()
                .ConfigureServices(services =>
                {
                    services.AddSingleton<ClusterClientService>();
                    services.AddHostedService(s => s.GetRequiredService<ClusterClientService>());
                })
                .Build();

            // 等待 Orleans 客户端连接
            var clientService = host.Services.GetRequiredService<ClusterClientService>();
            await Task.Delay(2000);

            if (clientService.Client == null)
            {
                Log.Error("Failed to connect to Orleans Cluster. Make sure ProjectU.Cluster is running.");
                return;
            }

            Log.Information("Connected to Orleans Cluster");
            Console.WriteLine("========================================");
            Console.WriteLine("  Welcome to ProjectU.Game Console!");
            Console.WriteLine("  Type 'help' for available commands");
            Console.WriteLine("  Session: {SessionId}", sessionId);
            Console.WriteLine("========================================\n");

            // 创建会话和命令处理器
            var session = new PlayerSession(
                clientService.Client,
                sessionId,
                onDataUpdated: (data) =>
                {
                    // 数据更新时显示状态
                },
                onKickedOut: () =>
                {
                    Log.Warning("Player session kicked out");
                }
            );

            var processor = new CommandProcessor(session);

            // 主循环
            while (true)
            {
                Console.Write("> ");
                var input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                {
                    continue;
                }

                if (input.ToLower() == "exit")
                {
                    break;
                }

                // 为每个命令生成 TraceId
                using (LogContext.WithTrace(TraceIdGenerator.Generate()))
                {
                    await processor.ProcessAsync(input);
                }
            }

            // 清理
            session.Dispose();
            await host.StopAsync();

            Log.Information("Goodbye!");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application failed");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
