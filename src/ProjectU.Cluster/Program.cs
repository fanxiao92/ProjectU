// <copyright file="Program.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using ProjectU.Cluster.Grains.Implementations;
using ProjectU.Shared.Configuration;
using ProjectU.Shared.Logging;
using Serilog;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Cluster - Orleans Silo";

        // 构建配置
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        // 加载选项
        var orleansOptions = configuration.GetSection("Orleans").Get<OrleansOptions>()
            ?? new OrleansOptions();
        var applicationOptions = configuration.GetSection("Application").Get<ApplicationOptions>()
            ?? new ApplicationOptions();
        var storageOptions = configuration.GetSection("Storage").Get<StorageOptions>()
            ?? new StorageOptions();

        // 配置 Serilog（使用加载的配置）
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("LoggingConfig.json", optional: false, reloadOnChange: true)
                .Build())
            .Enrich.FromLogContext()
            .Enrich.WithProperty("service.name", applicationOptions.ServiceName)
            .Enrich.WithProperty("service.version", applicationOptions.ServiceVersion)
            .Enrich.WithProperty("service.environment", applicationOptions.Environment)
            .Enrich.WithProperty("event.dataset", applicationOptions.EventDataset)
            .CreateLogger();

        try
        {
            Log.Information("Starting ProjectU.Cluster (Orleans Silo)...");
            Log.Information(
                "Configuration: ClusterId={ClusterId}, ServiceId={ServiceId}",
                orleansOptions.ClusterId, orleansOptions.ServiceId);

            var host = new HostBuilder()
                .ConfigureServices(services =>
                {
                    // 注册配置选项
                    services.Configure<OrleansOptions>(configuration.GetSection("Orleans"));
                    services.Configure<ApplicationOptions>(configuration.GetSection("Application"));
                    services.Configure<StorageOptions>(configuration.GetSection("Storage"));
                })
                .UseSerilog()
                .UseOrleans(siloBuilder =>
                {
                    siloBuilder
                        .UseLocalhostClustering()
                        .Configure<ClusterOptions>(options =>
                        {
                            options.ClusterId = orleansOptions.ClusterId;
                            options.ServiceId = orleansOptions.ServiceId;
                        })
                        .ConfigureServices(services =>
                        {
                            // Orleans 会自动使用 Serilog
                        })
                        .AddMemoryGrainStorage(storageOptions.DefaultProvider);
                })
                .Build();

            await host.StartAsync();

            Log.Information("ProjectU.Cluster is running.");
            Log.Information("Press ENTER to stop...");
            Console.ReadLine();

            Log.Information("Shutting down...");
            await host.StopAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Application start-up failed");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
