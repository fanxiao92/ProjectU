using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using ProjectU.Cluster.Grains.Implementations;

namespace ProjectU.Cluster;

public class Program
{
    public static async Task Main(string[] args)
    {
        Console.Title = "ProjectU.Cluster - Orleans Silo";

        var host = new HostBuilder()
            .UseOrleans(siloBuilder =>
            {
                siloBuilder
                    .UseLocalhostClustering() // 开发环境使用 localhost 集群
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = "ProjectUCluster";
                        options.ServiceId = "ProjectUService";
                    })
                    .ConfigureLogging(logging => logging.AddConsole())
                    .AddMemoryGrainStorage("Default"); // 使用内存存储（开发环境）
            })
            .ConfigureLogging(logging => logging.AddConsole())
            .Build();

        Console.WriteLine("Starting ProjectU.Cluster (Orleans Silo)...");
        await host.StartAsync();
        Console.WriteLine("ProjectU.Cluster is running.");
        Console.WriteLine("Press ENTER to stop...");
        Console.ReadLine();

        Console.WriteLine("Shutting down...");
        await host.StopAsync();
    }
}
