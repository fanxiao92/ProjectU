using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using ProjectU.Cluster.Grains.Implementations;
using ProjectU.Shared.Logging;
using Serilog;

namespace ProjectU.Cluster;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Cluster - Orleans Silo";

        // 配置 Serilog
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("LoggingConfig.json", optional: false, reloadOnChange: true)
                .Build())
            .CreateLogger();

        try
        {
            Log.Information("Starting ProjectU.Cluster (Orleans Silo)...");

            var host = new HostBuilder()
                .UseSerilog()
                .UseOrleans(siloBuilder =>
                {
                    siloBuilder
                        .UseLocalhostClustering()
                        .Configure<ClusterOptions>(options =>
                        {
                            options.ClusterId = "ProjectUCluster";
                            options.ServiceId = "ProjectUService";
                        })
                        .ConfigureServices(services =>
                        {
                            // Orleans 会自动使用 Serilog
                        })
                        .AddMemoryGrainStorage("Default");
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
