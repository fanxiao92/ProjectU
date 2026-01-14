// <copyright file="SessionToken.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 会话令牌，代表操作权限（锁）
/// 只要持有有效 token，就可以操作该玩家的数据.
/// </summary>
public class SessionToken
{
    public Guid TokenId { get; set; }

    public string PlayerId { get; set; } = string.Empty;

    public string GameInstanceId { get; set; } = string.Empty;

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Gets a value indicating whether token 是否有效（未过期）.
    /// </summary>
    public bool IsValid => DateTime.UtcNow <= this.ExpiresAt;

    public static SessionToken Create(string playerId, string gameInstanceId, int expirationMinutes = 30)
    {
        return new SessionToken
        {
            TokenId = Guid.NewGuid(),
            PlayerId = playerId,
            GameInstanceId = gameInstanceId,
            IssuedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes),
        };
    }
}
