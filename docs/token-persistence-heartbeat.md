# Token 持久化和心跳续期机制

## 问题背景

在分布式系统中，Token 作为操作权限锁，需要解决两个关键问题：

1. **节点故障恢复**：当 Orleans 节点重启或 Grain 重新激活时，内存中的 Token 信息会丢失
2. **锁续期问题**：正常的分布式锁都有续期机制，防止持有者故障时锁永远不释放

## 解决方案

### 1. Token 持久化

将 Token 信息持久化到 `PlayerData` 中：

```csharp
public class PlayerData
{
    // 游戏数据
    public int HP { get; set; }
    public string Status { get; set; }

    // Token 持久化信息
    public SessionToken? CurrentToken { get; set; }
    public DateTime LastHeartbeatTime { get; set; }

    // Token 过期检查（基于心跳时间）
    public bool IsTokenExpired
    {
        get
        {
            if (CurrentToken == null) return true;
            var heartbeatTimeout = TimeSpan.FromMinutes(2);
            return DateTime.UtcNow - LastHeartbeatTime > heartbeatTimeout;
        }
    }
}
```

### 2. 心跳续期机制

#### 客户端（Game 实例）

```csharp
// 每 30 秒发送一次心跳（应小于服务器端的超时时间）
private const int HeartbeatIntervalSeconds = 30;

private async Task SendHeartbeatAsync()
{
    var isValid = await _playerGrain.HeartbeatAsync(_token);
    if (!isValid)
    {
        // 心跳失败，Token 已失效
        await LogoutAsync();
    }
}
```

#### 服务器端（PlayerGrain）

```csharp
public Task<bool> HeartbeatAsync(SessionToken token)
{
    // 验证 Token
    if (!ValidateToken(token, out var error))
    {
        return Task.FromResult(false);
    }

    // 更新心跳时间（续期）
    _data.LastHeartbeatTime = DateTime.UtcNow;

    // Orleans 自动持久化 _data
    return Task.FromResult(true);
}
```

### 3. Grain 激活时的过期检查

```csharp
public override Task OnActivateAsync(CancellationToken cancellationToken)
{
    var playerId = this.GetPrimaryKeyString();

    // 检查 Token 是否过期
    if (_data.CurrentToken != null && _data.IsTokenExpired)
    {
        _logger.LogInformation("Token expired for player {PlayerId}, cleaning up", playerId);

        // 清除过期的 Token
        _data.CurrentToken = null;
        _data.Status = "Offline";
        _currentObserver = null;
    }

    return Task.CompletedTask;
}
```

## 工作流程

### 正常流程

```
时间轴：
0s     30s    60s    90s    120s
|------|------|------|------|
Login  ❤️     ❤️     ❤️     [超时]

- Login: 创建 Token，LastHeartbeatTime = now
- 30s:  发送心跳，LastHeartbeatTime = now (续期)
- 60s:  发送心跳，LastHeartbeatTime = now (续期)
- 90s:  发送心跳，LastHeartbeatTime = now (续期)
- 120s: 如果没有心跳，Token 过期
```

### 节点故障恢复

```
节点 A 持有 Token:
1. LastHeartbeatTime = 10:00:00
2. 节点 A 崩溃（无法继续发送心跳）
3. 10:02:01 时，Token 超过 2 分钟，标记为过期

节点 A 重启/Grain 重新激活:
1. OnActivateAsync 被调用
2. 检查 IsTokenExpired = true
3. 清除 CurrentToken，设置 Status = "Offline"
4. 玩家可以重新登录
```

### 分布式锁续期对比

| 特性 | 传统分布式锁 (Redis) | ProjectU Token |
|------|---------------------|----------------|
| 锁持有 | 客户端持有 | Game 实例持有 Token |
| 续期机制 | 客户端定时续期 | 客户端定时发送心跳 |
| 过期检测 | 服务器端检查 TTL | 服务器端检查心跳时间 |
| 故障恢复 | 锁自动过期 | Token 自动失效 |
| 持久化 | 不持久化 | Token 持久化到存储 |

## 时间参数配置

| 参数 | 客户端 | 服务器端 | 说明 |
|------|--------|----------|------|
| **心跳间隔** | 30 秒 | - | 客户端发送心跳的频率 |
| **心跳超时** | - | 2 分钟 | 服务器端判定 Token 过期的时间 |
| **Token 过期** | 30 分钟 | - | Token 的最大有效期（双重保险） |

**设计原则**：
- 心跳间隔 << 心跳超时（30s << 2min）
- 允许几次心跳丢失（容忍网络抖动）
- Token 过期时间作为最后保障（防止长时间挂起）

## 优势

1. **容错性**：节点重启后可以恢复 Token 状态
2. **自动清理**：心跳超时自动失效 Token
3. **防止死锁**：客户端崩溃后 Token 自动释放
4. **可续期**：正常使用中可以持续持有 Token
5. **持久化**：Token 信息不会因 Grain 重新激活而丢失

## 示例输出

```
> login player1
Logged in successfully! Welcome, player1!
Token issued: a1b2c3d4...
Heartbeat interval: 30s

> addhp 10
HP increased by 10. Current HP: 110

[DEBUG] Heartbeat sent at 14:30:30
[DEBUG] Heartbeat sent at 14:31:00
[DEBUG] Heartbeat sent at 14:31:30

# 如果网络故障，心跳失败
[!] Heartbeat failed - token may be invalid
# 自动登出

# 如果服务器重启
[PlayerGrain] Activating grain for player: player1
[PlayerGrain] Token expired for player player1, cleaning up
# Token 自动清理，可以重新登录
```

## 总结

通过 **Token 持久化 + 心跳续期机制**，实现了类似 Redis 分布式锁的功能，同时具备 Orleans 的容错特性：
- Token 不会因节点重启而丢失
- 客户端崩溃后 Token 自动释放
- 支持长时间持锁（通过续期）
- 多层保障（心跳超时 + Token 过期时间）
