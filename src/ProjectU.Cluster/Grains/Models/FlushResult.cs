// <copyright file="FlushResult.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// Flush 结果.
/// </summary>
public class FlushResult
{
    public bool Success { get; set; }

    public PlayerData? ServerData { get; set; }

    public string Message { get; set; } = string.Empty;

    public bool TokenInvalid { get; set; }

    public bool KickedOut { get; set; }

    public static FlushResult Succeed(PlayerData serverData)
    {
        return new FlushResult
        {
            Success = true,
            ServerData = serverData,
            Message = "Flush successful",
        };
    }

    public static FlushResult CreateTokenInvalid()
    {
        return new FlushResult
        {
            Success = false,
            TokenInvalid = true,
            Message = "Token is invalid or expired",
        };
    }

    public static FlushResult Kicked()
    {
        return new FlushResult
        {
            Success = false,
            KickedOut = true,
            Message = "You have been kicked out due to new login",
        };
    }

    public static FlushResult Failed(string message)
    {
        return new FlushResult
        {
            Success = false,
            Message = message,
        };
    }
}
