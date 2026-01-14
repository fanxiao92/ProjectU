// <copyright file="LoginResult.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 登录结果.
/// </summary>
public class LoginResult
{
    public bool Success { get; set; }

    public SessionToken? Token { get; set; }

    public PlayerData? InitialData { get; set; }

    public string Message { get; set; } = string.Empty;

    public static LoginResult Succeed(SessionToken token, PlayerData data)
    {
        return new LoginResult
        {
            Success = true,
            Token = token,
            InitialData = data,
            Message = "Login successful",
        };
    }

    public static LoginResult Failed(string message)
    {
        return new LoginResult
        {
            Success = false,
            Message = message,
        };
    }
}
