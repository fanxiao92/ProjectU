namespace ProjectU.Cluster.Grains.Models;

/// <summary>
/// 游戏数据，用于累积本地修改并定期 flush 到 PlayerGrain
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
}
