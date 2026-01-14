using Orleans;
using ProjectU.Cluster.Grains.Interfaces;
using ProjectU.Cluster.Grains.Models;
using ProjectU.Shared.Orleans;
using Microsoft.Extensions.Logging;

namespace ProjectU.Cluster.Grains.Implementations;

/// <summary>
/// 玩家 Grain 实现
/// 负责玩家状态管理、数据持久化和会话控制
/// 支持持久化存储和 Token 续期机制
/// </summary>
public class PlayerGrain : Grain, IPlayerGrain
{
    private readonly ILogger<PlayerGrain> _logger;

    // 持久化状态（Orleans 自动持久化到存储）
    private PlayerData _data = new();

    // 临时的观察者引用（不需要持久化）
    private IGameSessionObserver? _currentObserver;

    // Token 心跳超时时间
    private const int HeartbeatTimeoutMinutes = 2;
    private const int TokenExpirationMinutes = 30;

    public PlayerGrain(ILogger<PlayerGrain> logger)
    {
        _logger = logger;
    }

    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        // 从 RequestContext 自动注入到日志上下文
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            _logger.LogInformation("[PlayerGrain] Activating grain for player: {PlayerId}", playerId);

            // 检查 Token 是否过期
            if (_data.CurrentToken != null && _data.IsTokenExpired)
            {
                _logger.LogInformation("[PlayerGrain] Token expired for player {PlayerId}, cleaning up", playerId);
                _data.CurrentToken = null;
                _data.Status = "Offline";
                _currentObserver = null;
            }

            return Task.CompletedTask;
        }
    }

    public async Task<LoginResult> LoginAsync(string gameInstanceId, IGameSessionObserver? observer = null)
    {
        // 从 RequestContext 自动注入到日志上下文
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            _logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to login from GameInstance {GameInstanceId}",
                playerId, gameInstanceId);

            // 如果已有玩家登录且 Token 未过期，踢掉旧的
            if (_data.CurrentToken != null && !_data.IsTokenExpired && _currentObserver != null)
            {
                _logger.LogInformation("[PlayerGrain] Player {PlayerId} is already logged in at {OldGameInstance}, kicking out...",
                    playerId, _data.CurrentToken.GameInstanceId);

                // 异步通知旧实例下线，不等待完成
                _ = Task.Run(() =>
                {
                    try
                    {
                        _currentObserver.OnKickedOut($"New login from {gameInstanceId}");
                        _logger.LogInformation("[PlayerGrain] Successfully kicked out old session for player {PlayerId}", playerId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "[PlayerGrain] Failed to notify old session for player {PlayerId}", playerId);
                    }
                });

                // 立即清除旧的 token 和 observer
                _data.CurrentToken = null;
                _currentObserver = null;
            }

            // 创建新的 token
            var token = SessionToken.Create(playerId, gameInstanceId, TokenExpirationMinutes);
            _data.CurrentToken = token;
            _currentObserver = observer;
            _data.LastHeartbeatTime = DateTime.UtcNow;

            // 更新状态为在线
            _data.Status = "Online";
            _data.LastModifiedAt = DateTime.UtcNow;

            _logger.LogInformation("[PlayerGrain] Player {PlayerId} logged in successfully. Token: {TokenId}, Expires: {ExpiresAt}",
                playerId, token.TokenId, token.ExpiresAt);

            // Orleans 会自动持久化 _data 到存储
            return LoginResult.Succeed(token, ClonePlayerData());
        }
    }

    public Task LogoutAsync(SessionToken token)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            _logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to logout", playerId);

            if (!ValidateToken(token, out var error))
            {
                _logger.LogWarning("[PlayerGrain] Logout failed for player {PlayerId}: {Error}", playerId, error);
                return Task.CompletedTask;
            }

            // 清除会话
            _data.CurrentToken = null;
            _currentObserver = null;
            _data.Status = "Offline";
            _data.LastModifiedAt = DateTime.UtcNow;

            _logger.LogInformation("[PlayerGrain] Player {PlayerId} logged out successfully", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.CompletedTask;
        }
    }

    public Task<FlushResult> FlushDataAsync(SessionToken token, PlayerData data)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();

            // 验证 token
            if (!ValidateToken(token, out var error))
            {
                _logger.LogWarning("[PlayerGrain] Token validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(FlushResult.CreateTokenInvalid());
            }

            _logger.LogDebug("[PlayerGrain] Flushing data for player {PlayerId}: HP={HP}, Status={Status}",
                playerId, data.HP, data.Status);

            // 合并数据（保留 CurrentToken 和 LastHeartbeatTime）
            _data.HP = Math.Clamp(data.HP, 0, _data.MaxHP);
            _data.Level = data.Level;
            _data.Experience = data.Experience;
            _data.Status = data.Status;
            _data.LastModifiedAt = DateTime.UtcNow;

            // 注意：CurrentToken 和 LastHeartbeatTime 保持不变，由登录和心跳管理

            _logger.LogDebug("[PlayerGrain] Data flushed successfully for player {PlayerId}", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.FromResult(FlushResult.Succeed(ClonePlayerData()));
        }
    }

    public Task<PlayerData> GetDataAsync()
    {
        return Task.FromResult(ClonePlayerData());
    }

    public Task<bool> HeartbeatAsync(SessionToken token)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();

            if (!ValidateToken(token, out var error))
            {
                _logger.LogDebug("[PlayerGrain] Heartbeat validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(false);
            }

            // 更新心跳时间（续期）
            _data.LastHeartbeatTime = DateTime.UtcNow;
            _logger.LogTrace("[PlayerGrain] Heartbeat updated for player {PlayerId}", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// 验证 token 是否有效
    /// </summary>
    private bool ValidateToken(SessionToken? token, out string? error)
    {
        error = null;

        if (token == null)
        {
            error = "Token is null";
            return false;
        }

        if (_data.CurrentToken == null)
        {
            error = "No active session";
            return false;
        }

        if (_data.CurrentToken.TokenId != token.TokenId)
        {
            error = $"Token mismatch: expected {_data.CurrentToken.TokenId}, got {token.TokenId}";
            return false;
        }

        // 检查心跳超时（而不是 Token 的 ExpiresAt）
        if (_data.IsTokenExpired)
        {
            error = $"Token expired (heartbeat timeout): last heartbeat at {_data.LastHeartbeatTime}";
            return false;
        }

        return true;
    }

    /// <summary>
    /// 克隆玩家数据（避免返回引用）
    /// </summary>
    private PlayerData ClonePlayerData()
    {
        return new PlayerData
        {
            PlayerId = _data.PlayerId,
            HP = _data.HP,
            MaxHP = _data.MaxHP,
            Level = _data.Level,
            Experience = _data.Experience,
            Status = _data.Status,
            LastModifiedAt = _data.LastModifiedAt,
            CurrentToken = _data.CurrentToken,
            LastHeartbeatTime = _data.LastHeartbeatTime
        };
    }
}
