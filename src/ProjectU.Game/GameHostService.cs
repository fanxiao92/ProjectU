// <copyright file="GameHostService.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Game;

using System.ComponentModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectU.Game.Commands;
using ProjectU.Game.Services;

/// <summary>
/// 游戏主机服务，负责处理命令行交互和生命周期管理.
/// </summary>
public class GameHostService : BackgroundService
{
    private readonly ILogger<GameHostService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly IHostApplicationLifetime _appLifetime;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameHostService"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="appLifetime">The application lifetime.</param>
    /// <param name="configuration">The configuration.</param>
    public GameHostService(
        ILogger<GameHostService> logger,
        IServiceProvider serviceProvider,
        IHostApplicationLifetime appLifetime,
        IConfiguration configuration)
    {
        this._logger = logger;
        this._serviceProvider = serviceProvider;
        this._appLifetime = appLifetime;
        this._configuration = configuration;
    }

    /// <inheritdoc/>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 获取 SessionId（从配置或生成新的）
        var sessionId = this._configuration["SessionId"] ?? $"GameInstance_{Guid.NewGuid().ToString()[..8]}";

        // 获取 Orleans 客户端
        var clientService = this._serviceProvider.GetRequiredService<ClusterClientService>();

        // 等待客户端连接
        await Task.Delay(2000, stoppingToken);

        if (clientService.Client == null)
        {
            this._logger.LogError(
                "Failed to connect to Orleans Cluster. Make sure ProjectU.Cluster is running.");
            this._appLifetime.StopApplication();
            return;
        }

        this._logger.LogInformation("Connected to Orleans Cluster");
        Console.WriteLine("========================================");
        Console.WriteLine("  Welcome to ProjectU.Game Console!");
        Console.WriteLine("  Type 'help' for available commands");
        Console.WriteLine("  Type 'exit' to quit");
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
                this._logger.LogWarning("Player session kicked out");
            });

        var processor = new CommandProcessor(session);

        // 注册停止时的清理逻辑
        this._appLifetime.ApplicationStopping.Register(() =>
        {
            this._logger.LogInformation("Shutting down...");
            session.Dispose();
        });

        // 主循环（监听控制台输入）
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                Console.Write("> ");
                var input = await Console.In.ReadLineAsync(stoppingToken);

                if (string.IsNullOrWhiteSpace(input))
                {
                    continue;
                }

                if (input?.ToLower() == "exit")
                {
                    break;
                }

                try
                {
                    await processor.ProcessAsync(input!);
                }
                catch (Exception ex)
                {
                    this._logger.LogError(ex, "Error processing command: {Command}", input);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常关闭（Ctrl+C）
        }
        finally
        {
            this._logger.LogInformation("Goodbye!");
            this._appLifetime.StopApplication();
        }
    }
}
