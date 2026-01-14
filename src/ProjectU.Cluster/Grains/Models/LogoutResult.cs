// <copyright file="LogoutResult.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 登出结果.
/// </summary>
public class LogoutResult
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public static LogoutResult Succeed()
    {
        return new LogoutResult
        {
            Success = true,
            Message = "Logout successful",
        };
    }

    public static LogoutResult Failed(string message)
    {
        return new LogoutResult
        {
            Success = false,
            Message = message,
        };
    }
}
