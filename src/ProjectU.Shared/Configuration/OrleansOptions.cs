// <copyright file="OrleansOptions.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Shared.Configuration;

/// <summary>
/// Orleans 集群和客户端配置选项.
/// </summary>
public class OrleansOptions
{
    /// <summary>
    /// Gets or sets 集群 ID - Silo 和 Client 必须匹配.
    /// </summary>
    public string ClusterId { get; set; } = "ProjectUCluster";

    /// <summary>
    /// Gets or sets 服务 ID - Silo 和 Client 必须匹配.
    /// </summary>
    public string ServiceId { get; set; } = "ProjectUService";
}
