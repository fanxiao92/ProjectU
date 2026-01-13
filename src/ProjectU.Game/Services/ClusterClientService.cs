using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;

namespace ProjectU.Game.Services;

/// <summary>
/// Orleans 客户端服务，管理与 Cluster 的连接
/// </summary>
public class ClusterClientService : IHostedService, IAsyncDisposable
{
    private readonly ILogger<ClusterClientService> _logger;
    private IClusterClient? _client;

    public IClusterClient Client => _client ?? throw new InvalidOperationException("Client not initialized");

    public ClusterClientService(ILogger<ClusterClientService> logger)
    {
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Connecting to Orleans Cluster...");

        _client = new HostBuilder()
            .UseOrleansClient(clientBuilder =>
            {
                clientBuilder
                    .UseLocalhostClustering()
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = "ProjectUCluster";
                        options.ServiceId = "ProjectUService";
                    });
            })
            .Build()
            .Services
            .GetRequiredService<IClusterClient>();

        _logger.LogInformation("Connected to Orleans Cluster successfully");
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_client != null)
        {
            _logger.LogInformation("Disconnecting from Orleans Cluster...");
            (_client as IDisposable)?.Dispose();
            _client = null;
            _logger.LogInformation("Disconnected");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_client != null)
        {
            (_client as IDisposable)?.Dispose();
            _client = null;
        }
        await ValueTask.CompletedTask;
    }
}
