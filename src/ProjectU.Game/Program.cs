using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ProjectU.Game.Commands;
using ProjectU.Game.Services;

namespace ProjectU.Game;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Game - Console Client";

        var host = Host.CreateDefaultBuilder(args)
            .ConfigureServices(services =>
            {
                services.AddSingleton<ClusterClientService>();
                services.AddHostedService(s => s.GetRequiredService<ClusterClientService>());
            })
            .Build();

        // 等待 Orleans 客户端连接
        var clientService = host.Services.GetRequiredService<ClusterClientService>();
        await Task.Delay(2000); // 等待连接建立

        if (clientService.Client == null)
        {
            Console.WriteLine("Failed to connect to Orleans Cluster. Make sure ProjectU.Cluster is running.");
            return;
        }

        Console.WriteLine("Connected to Orleans Cluster.");
        Console.WriteLine("========================================");
        Console.WriteLine("  Welcome to ProjectU.Game Console!");
        Console.WriteLine("  Type 'help' for available commands");
        Console.WriteLine("========================================\n");

        // 生成唯一的 Game 实例 ID
        var gameInstanceId = $"GameInstance_{Guid.NewGuid().ToString()[..8]}";

        // 创建会话和命令处理器
        var session = new PlayerSession(
            clientService.Client,
            gameInstanceId,
            onDataUpdated: (data) =>
            {
                // 数据更新时可以触发 UI 更新（暂时不需要）
            },
            onKickedOut: () =>
            {
                // 被踢下线时清理会话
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

            await processor.ProcessAsync(input);
        }

        // 清理
        session.Dispose();
        await host.StopAsync();

        Console.WriteLine("Goodbye!");
    }
}
