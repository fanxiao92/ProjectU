using Orleans;
using ProjectU.Cluster.Grains.Interfaces;
using ProjectU.Cluster.Grains.Models;
using Microsoft.Extensions.Logging;

namespace ProjectU.Cluster.Grains.Implementations;

/// <summary>
/// 玩家 Grain 实现
/// 负责玩家状态管理、数据持久化和会话控制
/// </summary>
public class PlayerGrain : Grain, IPlayerGrain
{
    private readonly ILogger<PlayerGrain> _logger;
    private PlayerData _data = new();
    private SessionToken? _currentToken;
    private IGameSessionObserver? _currentObserver;

    // Token 默认有效期（分钟）
    private const int DefaultTokenExpirationMinutes = 30;

    public PlayerGrain(ILogger<PlayerGrain> logger)
    {
        _logger = logger;
    }

    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        var playerId = this.GetPrimaryKeyString();
        _logger.LogInformation("[PlayerGrain] Activating grain for player: {PlayerId}", playerId);

        // 初始化玩家数据（首次激活）
        _data.PlayerId = playerId;
        _data.HP = 100;
        _data.MaxHP = 100;
        _data.Status = "Offline";

        return Task.CompletedTask;
    }

    public async Task<LoginResult> LoginAsync(string gameInstanceId, IGameSessionObserver? observer = null)
    {
        var playerId = this.GetPrimaryKeyString();
        _logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to login from GameInstance {GameInstanceId}",
            playerId, gameInstanceId);

        // 如果已有玩家登录，踢掉旧的
        if (_currentToken != null && _currentObserver != null)
        {
            _logger.LogInformation("[PlayerGrain] Player {PlayerId} is already logged in at {OldGameInstance}, kicking out...",
                playerId, _currentToken.GameInstanceId);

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
            _currentToken = null;
            _currentObserver = null;
        }

        // 创建新的 token
        var token = SessionToken.Create(playerId, gameInstanceId, DefaultTokenExpirationMinutes);
        _currentToken = token;
        _currentObserver = observer;

        // 更新状态为在线
        _data.Status = "Online";
        _data.LastModifiedAt = DateTime.UtcNow;

        _logger.LogInformation("[PlayerGrain] Player {PlayerId} logged in successfully. Token: {TokenId}, Expires: {ExpiresAt}",
            playerId, token.TokenId, token.ExpiresAt);

        return LoginResult.Succeed(token, ClonePlayerData());
    }

    public Task LogoutAsync(SessionToken token)
    {
        var playerId = this.GetPrimaryKeyString();
        _logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to logout", playerId);

        if (!ValidateToken(token, out var error))
        {
            _logger.LogWarning("[PlayerGrain] Logout failed for player {PlayerId}: {Error}", playerId, error);
            return Task.CompletedTask;
        }

        // 清除会话
        _currentToken = null;
        _currentObserver = null;
        _data.Status = "Offline";
        _data.LastModifiedAt = DateTime.UtcNow;

        _logger.LogInformation("[PlayerGrain] Player {PlayerId} logged out successfully", playerId);
        return Task.CompletedTask;
    }

    public async Task<FlushResult> FlushDataAsync(SessionToken token, PlayerData data)
    {
        var playerId = this.GetPrimaryKeyString();

        // 验证 token
        if (!ValidateToken(token, out var error))
        {
            _logger.LogWarning("[PlayerGrain] Token validation failed for player {PlayerId}: {Error}", playerId, error);
            return FlushResult.CreateTokenInvalid();
        }

        _logger.LogDebug("[PlayerGrain] Flushing data for player {PlayerId}: HP={HP}, Status={Status}",
            playerId, data.HP, data.Status);

        // 合并数据
        _data.HP = Math.Clamp(data.HP, 0, _data.MaxHP);
        _data.Level = data.Level;
        _data.Experience = data.Experience;
        _data.Status = data.Status;
        _data.LastModifiedAt = DateTime.UtcNow;

        _logger.LogDebug("[PlayerGrain] Data flushed successfully for player {PlayerId}", playerId);

        return FlushResult.Succeed(ClonePlayerData());
    }

    public Task<PlayerData> GetDataAsync()
    {
        return Task.FromResult(ClonePlayerData());
    }

    public Task<bool> HeartbeatAsync(SessionToken token)
    {
        var isValid = ValidateToken(token, out _);
        return Task.FromResult(isValid);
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

        if (_currentToken == null)
        {
            error = "No active session";
            return false;
        }

        if (_currentToken.TokenId != token.TokenId)
        {
            error = $"Token mismatch: expected {_currentToken.TokenId}, got {token.TokenId}";
            return false;
        }

        if (!_currentToken.IsValid)
        {
            error = $"Token expired at {_currentToken.ExpiresAt}";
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
            LastModifiedAt = _data.LastModifiedAt
        };
    }
}
