// <copyright file="ApplicationOptions.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Shared.Configuration;

/// <summary>
/// 应用程序级别配置选项.
/// </summary>
public class ApplicationOptions
{
    /// <summary>
    /// Gets or sets 应用环境 (Development, Production 等).
    /// </summary>
    public string Environment { get; set; } = "Development";

    /// <summary>
    /// Gets or sets 服务名称（用于日志和标识）.
    /// </summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets 服务版本（用于日志）.
    /// </summary>
    public string ServiceVersion { get; set; } = "1.0.0";

    /// <summary>
    /// Gets or sets eCS 日志的 event.dataset.
    /// </summary>
    public string EventDataset { get; set; } = string.Empty;
}
