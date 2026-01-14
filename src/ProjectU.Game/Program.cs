using Microsoft.Extensions.DependencyInjection;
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

            // 使用 ServiceCollection 手动构建，无需 Host.CreateDefaultBuilder
            var services = new ServiceCollection();

            // 配置日志
            services.AddLogging(logging => logging.AddSerilog());

            // 注册服务
            services.AddSingleton<ClusterClientService>();
            services.AddHostedService(s => s.GetRequiredService<ClusterClientService>());

            // 构建服务提供者
            var provider = services.BuildServiceProvider();

            // 获取 hosted service 并启动
            var clientService = provider.GetRequiredService<ClusterClientService>();

            // 等待客户端连接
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
            Console.WriteLine($"  Session: {sessionId}");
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

                // TraceId 由 PlayerSession 内部生成和传播，无需手动设置
                await processor.ProcessAsync(input);
            }

            // 清理
            session.Dispose();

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
