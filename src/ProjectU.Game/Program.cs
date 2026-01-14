// <copyright file="Program.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Game;

using System.ComponentModel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ProjectU.Game.Services;
using ProjectU.Shared.Configuration;
using ProjectU.Shared.Logging;
using Serilog;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Game - Console Client";

        // 生成全局 SessionId（Game 实例级别）
        var sessionId = $"GameInstance_{Guid.NewGuid().ToString()[..8]}";

        // 使用 .NET Generic Host
        var builder = Host.CreateApplicationBuilder(args);

        // 配置控制台生命周期选项
        builder.Services.Configure<ConsoleLifetimeOptions>(opts =>
        {
            opts.SuppressStatusMessages = true;
        });

        // 加载配置
        builder.Configuration
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile("LoggingConfig.json", optional: false, reloadOnChange: true);

        // 配置 Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(builder.Configuration)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("SessionId", sessionId)
            .CreateLogger();

        builder.Services.AddSerilog(Log.Logger);

        // 绑定配置选项
        builder.Services
            .Configure<OrleansOptions>(builder.Configuration.GetSection("Orleans"))
            .Configure<ApplicationOptions>(builder.Configuration.GetSection("Application"));

        // 注册 Orleans 客户端服务
        builder.Services
            .AddSingleton<ClusterClientService>()
            .AddHostedService(sp => sp.GetRequiredService<ClusterClientService>());

        // 注册 Game 主机服务（处理命令行交互）
        builder.Services.AddHostedService<GameHostService>();

        var host = builder.Build();

        try
        {
            Log.Information("Starting ProjectU.Game Console Client...");
            Log.Information("SessionId: {SessionId}", sessionId);

            var orleansOptions = builder.Configuration.GetSection("Orleans").Get<OrleansOptions>()
                ?? new OrleansOptions();
            Log.Information(
                "Configuration: ClusterId={ClusterId}, ServiceId={ServiceId}",
                orleansOptions.ClusterId,
                orleansOptions.ServiceId);

            await host.RunAsync();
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
