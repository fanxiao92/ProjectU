namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 游戏数据，用于累积本地修改和定期 flush 到 PlayerGrain
/// 包含 Token 信息以支持持久化
/// </summary>
public class PlayerData
{
    public string PlayerId { get; set; } = string.Empty;
    public int HP { get; set; } = 100;
    public int MaxHP { get; set; } = 100;
    public int Level { get; set; } = 1;
    public int Experience { get; set; } = 0;
    public string Status { get; set; } = "Offline";

    /// <summary>
    /// 数据最后修改时间（用于判断哪个更新更新）
    /// </summary>
    public DateTime LastModifiedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// 当前会话 Token（持久化存储，节点重启后可恢复）
    /// </summary>
    public SessionToken? CurrentToken { get; set; }

    /// <summary>
    /// 最后一次心跳时间（用于检测过期会话）
    /// </summary>
    public DateTime LastHeartbeatTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Token 是否过期（检查心跳时间）
    /// </summary>
    public bool IsTokenExpired
    {
        get
        {
            if (CurrentToken == null) return true;

            // 如果超过 2 分钟没有心跳，认为 Token 已过期
            var heartbeatTimeout = TimeSpan.FromMinutes(2);
            return DateTime.UtcNow - LastHeartbeatTime > heartbeatTimeout;
        }
    }
}
