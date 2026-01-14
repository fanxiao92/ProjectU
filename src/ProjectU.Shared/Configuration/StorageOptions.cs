// <copyright file="StorageOptions.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Shared.Configuration;

/// <summary>
/// Grain 存储配置选项.
/// </summary>
public class StorageOptions
{
    /// <summary>
    /// Gets or sets 默认 Grain 存储提供者名称.
    /// </summary>
    public string DefaultProvider { get; set; } = "Default";

    /// <summary>
    /// Gets or sets 存储类型 (Memory, Azure, SqlServer 等).
    /// </summary>
    public string StorageType { get; set; } = "Memory";
}
