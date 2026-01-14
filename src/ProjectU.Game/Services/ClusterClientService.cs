// <copyright file="ClusterClientService.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Game.Services;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using ProjectU.Shared.Configuration;

/// <summary>
/// Orleans 客户端服务，管理与 Cluster 的连接.
/// </summary>
public class ClusterClientService : IHostedService, IAsyncDisposable
{
    private readonly ILogger<ClusterClientService> logger;
    private readonly OrleansOptions orleansOptions;
    private IClusterClient? client;

    /// <summary>
    /// Gets the Orleans 客户端实例.
    /// </summary>
    public IClusterClient Client => this.client ?? throw new InvalidOperationException("Client not initialized");

    /// <summary>
    /// Initializes a new instance of the <see cref="ClusterClientService"/> class.
    /// </summary>
    /// <param name="logger">日志记录器.</param>
    /// <param name="orleansOptions">Orleans 配置选项.</param>
    public ClusterClientService(
        ILogger<ClusterClientService> logger,
        IOptions<OrleansOptions> orleansOptions)
    {
        this.logger = logger;
        this.orleansOptions = orleansOptions.Value;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        this.logger.LogInformation("Connecting to Orleans Cluster...");
        this.logger.LogInformation(
            "ClusterId: {ClusterId}, ServiceId: {ServiceId}",
            this.orleansOptions.ClusterId,
            this.orleansOptions.ServiceId);

        // 使用 HostBuilder 创建 Orleans 客户端
        var hostBuilder = new HostBuilder()
            .UseOrleansClient(clientBuilder =>
            {
                clientBuilder
                    .UseLocalhostClustering()
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = this.orleansOptions.ClusterId;
                        options.ServiceId = this.orleansOptions.ServiceId;
                    });
            });

        var host = hostBuilder.Build();
        this.client = host.Services.GetRequiredService<IClusterClient>();

        this.logger.LogInformation("Connected to Orleans Cluster successfully");
    }

    /// <inheritdoc/>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (this.client != null)
        {
            this.logger.LogInformation("Disconnecting from Orleans Cluster...");
            (this.client as IDisposable)?.Dispose();
            this.client = null;
            this.logger.LogInformation("Disconnected");
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (this.client != null)
        {
            (this.client as IDisposable)?.Dispose();
            this.client = null;
        }

        await ValueTask.CompletedTask;
        GC.SuppressFinalize(this);
    }
}
