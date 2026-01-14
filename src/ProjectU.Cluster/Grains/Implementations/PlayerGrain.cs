// <copyright file="PlayerGrain.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Implementations;

using Microsoft.Extensions.Logging;
using Orleans;
using ProjectU.Cluster.Grains.Interfaces;
using ProjectU.Cluster.Grains.Models;
using ProjectU.Shared.Orleans;

/// <summary>
/// 玩家 Grain 实现
/// 负责玩家状态管理、数据持久化和会话控制
/// 支持持久化存储和 Token 续期机制.
/// </summary>
public class PlayerGrain : Grain, IPlayerGrain
{
    private readonly ILogger<PlayerGrain> _logger;

    // 持久化状态（Orleans 自动持久化到存储）
    private readonly PlayerData _data = new();

    // 临时的观察者引用（不需要持久化）
    private IGameSessionObserver? _currentObserver;
    private const int TokenExpirationMinutes = 30;

    public PlayerGrain(ILogger<PlayerGrain> logger)
    {
        this._logger = logger;
    }

    /// <inheritdoc/>
    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        // 从 RequestContext 自动注入到日志上下文
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            this._logger.LogInformation("[PlayerGrain] Activating grain for player: {PlayerId}", playerId);

            // 检查 Token 是否过期
            if (this._data.CurrentToken != null && this._data.IsTokenExpired)
            {
                this._logger.LogInformation("[PlayerGrain] Token expired for player {PlayerId}, cleaning up", playerId);
                this._data.CurrentToken = null;
                this._data.Status = "Offline";
                this._currentObserver = null;
            }

            return Task.CompletedTask;
        }
    }

    /// <inheritdoc/>
    public async Task<LoginResult> LoginAsync(string gameInstanceId, IGameSessionObserver? observer = null)
    {
        // 从 RequestContext 自动注入到日志上下文
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            this._logger.LogInformation(
                "[PlayerGrain] Player {PlayerId} attempting to login from GameInstance {GameInstanceId}",
                playerId, gameInstanceId);

            // 如果已有玩家登录且 Token 未过期，踢掉旧的
            if (this._data.CurrentToken != null && !this._data.IsTokenExpired && this._currentObserver != null)
            {
                this._logger.LogInformation(
                    "[PlayerGrain] Player {PlayerId} is already logged in at {OldGameInstance}, kicking out...",
                    playerId, this._data.CurrentToken.GameInstanceId);

                // 异步通知旧实例下线，不等待完成
                _ = Task.Run(() =>
                {
                    try
                    {
                        this._currentObserver.OnKickedOut($"New login from {gameInstanceId}");
                        this._logger.LogInformation("[PlayerGrain] Successfully kicked out old session for player {PlayerId}", playerId);
                    }
                    catch (Exception ex)
                    {
                        this._logger.LogError(ex, "[PlayerGrain] Failed to notify old session for player {PlayerId}", playerId);
                    }
                });

                // 立即清除旧的 token 和 observer
                this._data.CurrentToken = null;
                this._currentObserver = null;
            }

            // 创建新的 token
            var token = SessionToken.Create(playerId, gameInstanceId, TokenExpirationMinutes);
            this._data.CurrentToken = token;
            this._currentObserver = observer;
            this._data.LastHeartbeatTime = DateTime.UtcNow;

            // 更新状态为在线
            this._data.Status = "Online";
            this._data.LastModifiedAt = DateTime.UtcNow;

            this._logger.LogInformation(
                "[PlayerGrain] Player {PlayerId} logged in successfully. Token: {TokenId}, Expires: {ExpiresAt}",
                playerId, token.TokenId, token.ExpiresAt);

            // Orleans 会自动持久化 _data 到存储
            return LoginResult.Succeed(token, this.ClonePlayerData());
        }
    }

    /// <inheritdoc/>
    public Task LogoutAsync(SessionToken token)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            this._logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to logout", playerId);

            if (!this.ValidateToken(token, out var error))
            {
                this._logger.LogWarning("[PlayerGrain] Logout failed for player {PlayerId}: {Error}", playerId, error);
                return Task.CompletedTask;
            }

            // 清除会话
            this._data.CurrentToken = null;
            this._currentObserver = null;
            this._data.Status = "Offline";
            this._data.LastModifiedAt = DateTime.UtcNow;

            this._logger.LogInformation("[PlayerGrain] Player {PlayerId} logged out successfully", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.CompletedTask;
        }
    }

    /// <inheritdoc/>
    public Task<FlushResult> FlushDataAsync(SessionToken token, PlayerData data)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();

            // 验证 token
            if (!this.ValidateToken(token, out var error))
            {
                this._logger.LogWarning("[PlayerGrain] Token validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(FlushResult.CreateTokenInvalid());
            }

            this._logger.LogDebug(
                "[PlayerGrain] Flushing data for player {PlayerId}: HP={HP}, Status={Status}",
                playerId, data.HP, data.Status);

            // 合并数据（保留 CurrentToken 和 LastHeartbeatTime）
            this._data.HP = Math.Clamp(data.HP, 0, this._data.MaxHP);
            this._data.Level = data.Level;
            this._data.Experience = data.Experience;
            this._data.Status = data.Status;
            this._data.LastModifiedAt = DateTime.UtcNow;

            // 注意：CurrentToken 和 LastHeartbeatTime 保持不变，由登录和心跳管理
            this._logger.LogDebug("[PlayerGrain] Data flushed successfully for player {PlayerId}", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.FromResult(FlushResult.Succeed(this.ClonePlayerData()));
        }
    }

    /// <inheritdoc/>
    public Task<PlayerData> GetDataAsync()
    {
        return Task.FromResult(this.ClonePlayerData());
    }

    /// <inheritdoc/>
    public Task<bool> HeartbeatAsync(SessionToken token)
    {
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();

            if (!this.ValidateToken(token, out var error))
            {
                this._logger.LogDebug("[PlayerGrain] Heartbeat validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(false);
            }

            // 更新心跳时间（续期）
            this._data.LastHeartbeatTime = DateTime.UtcNow;
            this._logger.LogTrace("[PlayerGrain] Heartbeat updated for player {PlayerId}", playerId);

            // Orleans 会自动持久化 _data 到存储
            return Task.FromResult(true);
        }
    }

    /// <summary>
    /// 验证 token 是否有效.
    /// </summary>
    private bool ValidateToken(SessionToken? token, out string? error)
    {
        error = null;

        if (token == null)
        {
            error = "Token is null";
            return false;
        }

        if (this._data.CurrentToken == null)
        {
            error = "No active session";
            return false;
        }

        if (this._data.CurrentToken.TokenId != token.TokenId)
        {
            error = $"Token mismatch: expected {this._data.CurrentToken.TokenId}, got {token.TokenId}";
            return false;
        }

        // 检查心跳超时（而不是 Token 的 ExpiresAt）
        if (this._data.IsTokenExpired)
        {
            error = $"Token expired (heartbeat timeout): last heartbeat at {this._data.LastHeartbeatTime}";
            return false;
        }

        return true;
    }

    /// <summary>
    /// 克隆玩家数据（避免返回引用）.
    /// </summary>
    private PlayerData ClonePlayerData()
    {
        return new PlayerData
        {
            PlayerId = this._data.PlayerId,
            HP = this._data.HP,
            MaxHP = this._data.MaxHP,
            Level = this._data.Level,
            Experience = this._data.Experience,
            Status = this._data.Status,
            LastModifiedAt = this._data.LastModifiedAt,
            CurrentToken = this._data.CurrentToken,
            LastHeartbeatTime = this._data.LastHeartbeatTime,
        };
    }
}
