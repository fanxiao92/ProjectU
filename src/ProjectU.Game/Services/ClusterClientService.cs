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
    private readonly ILogger<ClusterClientService> _logger;
    private readonly OrleansOptions _orleansOptions;
    private IClusterClient? _client;

    /// <summary>
    /// Gets the Orleans 客户端实例.
    /// </summary>
    public IClusterClient Client => this._client ?? throw new InvalidOperationException("Client not initialized");

    /// <summary>
    /// Initializes a new instance of the <see cref="ClusterClientService"/> class.
    /// </summary>
    /// <param name="logger">日志记录器.</param>
    /// <param name="orleansOptions">Orleans 配置选项.</param>
    public ClusterClientService(
        ILogger<ClusterClientService> logger,
        IOptions<OrleansOptions> orleansOptions)
    {
        this._logger = logger;
        this._orleansOptions = orleansOptions.Value;
    }

    /// <inheritdoc/>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        this._logger.LogInformation("Connecting to Orleans Cluster...");
        this._logger.LogInformation(
            "ClusterId: {ClusterId}, ServiceId: {ServiceId}",
            this._orleansOptions.ClusterId,
            this._orleansOptions.ServiceId);

        // 使用 HostBuilder 创建 Orleans 客户端
        var hostBuilder = new HostBuilder()
            .UseOrleansClient(clientBuilder =>
            {
                clientBuilder
                    .UseLocalhostClustering()
                    .Configure<ClusterOptions>(options =>
                    {
                        options.ClusterId = this._orleansOptions.ClusterId;
                        options.ServiceId = this._orleansOptions.ServiceId;
                    });
            });

        var host = hostBuilder.Build();
        this._client = host.Services.GetRequiredService<IClusterClient>();

        this._logger.LogInformation("Connected to Orleans Cluster successfully");
    }

    /// <inheritdoc/>
    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (this._client != null)
        {
            this._logger.LogInformation("Disconnecting from Orleans Cluster...");
            (this._client as IDisposable)?.Dispose();
            this._client = null;
            this._logger.LogInformation("Disconnected");
        }
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (this._client != null)
        {
            (this._client as IDisposable)?.Dispose();
            this._client = null;
        }

        await ValueTask.CompletedTask;
        GC.SuppressFinalize(this);
    }
}
