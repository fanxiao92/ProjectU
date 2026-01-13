namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 会话令牌，代表操作权限（锁）
/// 只要持有有效 token，就可以操作该玩家的数据
/// </summary>
public class SessionToken
{
    public Guid TokenId { get; set; }
    public string PlayerId { get; set; } = string.Empty;
    public string GameInstanceId { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Token 是否有效（未过期）
    /// </summary>
    public bool IsValid => DateTime.UtcNow <= ExpiresAt;

    public static SessionToken Create(string playerId, string gameInstanceId, int expirationMinutes = 30)
    {
        return new SessionToken
        {
            TokenId = Guid.NewGuid(),
            PlayerId = playerId,
            GameInstanceId = gameInstanceId,
            IssuedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes)
        };
    }
}
