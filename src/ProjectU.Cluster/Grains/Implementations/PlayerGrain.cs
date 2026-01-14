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
    private readonly ILogger<PlayerGrain> logger;

    // 持久化状态（Orleans 自动持久化到存储）
    private readonly PlayerData data = new();

    // 临时的观察者引用（不需要持久化）
    private IGameSessionObserver? currentObserver;
    private const int TokenExpirationMinutes = 30;

    public PlayerGrain(ILogger<PlayerGrain> logger)
    {
        this.logger = logger;
    }

    /// <inheritdoc/>
    public override Task OnActivateAsync(CancellationToken cancellationToken)
    {
        // 从 RequestContext 自动注入到日志上下文
        using (TraceContextExtensions.InjectFromRequestContext())
        {
            var playerId = this.GetPrimaryKeyString();
            this.logger.LogInformation("[PlayerGrain] Activating grain for player: {PlayerId}", playerId);

            // 检查 Token 是否过期
            if (this.data.CurrentToken != null && this.data.IsTokenExpired)
            {
                this.logger.LogInformation("[PlayerGrain] Token expired for player {PlayerId}, cleaning up", playerId);
                this.data.CurrentToken = null;
                this.data.Status = "Offline";
                this.currentObserver = null;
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
            this.logger.LogInformation(
                "[PlayerGrain] Player {PlayerId} attempting to login from GameInstance {GameInstanceId}",
                playerId, gameInstanceId);

            // 如果已有玩家登录且 Token 未过期，踢掉旧的
            if (this.data.CurrentToken != null && !this.data.IsTokenExpired && this.currentObserver != null)
            {
                this.logger.LogInformation(
                    "[PlayerGrain] Player {PlayerId} is already logged in at {OldGameInstance}, kicking out...",
                    playerId, this.data.CurrentToken.GameInstanceId);

                // 异步通知旧实例下线，不等待完成
                _ = Task.Run(() =>
                {
                    try
                    {
                        this.currentObserver.OnKickedOut($"New login from {gameInstanceId}");
                        this.logger.LogInformation("[PlayerGrain] Successfully kicked out old session for player {PlayerId}", playerId);
                    }
                    catch (Exception ex)
                    {
                        this.logger.LogError(ex, "[PlayerGrain] Failed to notify old session for player {PlayerId}", playerId);
                    }
                });

                // 立即清除旧的 token 和 observer
                this.data.CurrentToken = null;
                this.currentObserver = null;
            }

            // 创建新的 token
            var token = SessionToken.Create(playerId, gameInstanceId, TokenExpirationMinutes);
            this.data.CurrentToken = token;
            this.currentObserver = observer;
            this.data.LastHeartbeatTime = DateTime.UtcNow;

            // 更新状态为在线
            this.data.Status = "Online";
            this.data.LastModifiedAt = DateTime.UtcNow;

            this.logger.LogInformation(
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
            this.logger.LogInformation("[PlayerGrain] Player {PlayerId} attempting to logout", playerId);

            if (!this.ValidateToken(token, out var error))
            {
                this.logger.LogWarning("[PlayerGrain] Logout failed for player {PlayerId}: {Error}", playerId, error);
                return Task.CompletedTask;
            }

            // 清除会话
            this.data.CurrentToken = null;
            this.currentObserver = null;
            this.data.Status = "Offline";
            this.data.LastModifiedAt = DateTime.UtcNow;

            this.logger.LogInformation("[PlayerGrain] Player {PlayerId} logged out successfully", playerId);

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
                this.logger.LogWarning("[PlayerGrain] Token validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(FlushResult.CreateTokenInvalid());
            }

            this.logger.LogDebug(
                "[PlayerGrain] Flushing data for player {PlayerId}: HP={HP}, Status={Status}",
                playerId, data.HP, data.Status);

            // 合并数据（保留 CurrentToken 和 LastHeartbeatTime）
            this.data.HP = Math.Clamp(data.HP, 0, this.data.MaxHP);
            this.data.Level = data.Level;
            this.data.Experience = data.Experience;
            this.data.Status = data.Status;
            this.data.LastModifiedAt = DateTime.UtcNow;

            // 注意：CurrentToken 和 LastHeartbeatTime 保持不变，由登录和心跳管理
            this.logger.LogDebug("[PlayerGrain] Data flushed successfully for player {PlayerId}", playerId);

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
                this.logger.LogDebug("[PlayerGrain] Heartbeat validation failed for player {PlayerId}: {Error}", playerId, error);
                return Task.FromResult(false);
            }

            // 更新心跳时间（续期）
            this.data.LastHeartbeatTime = DateTime.UtcNow;
            this.logger.LogTrace("[PlayerGrain] Heartbeat updated for player {PlayerId}", playerId);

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

        if (this.data.CurrentToken == null)
        {
            error = "No active session";
            return false;
        }

        if (this.data.CurrentToken.TokenId != token.TokenId)
        {
            error = $"Token mismatch: expected {this.data.CurrentToken.TokenId}, got {token.TokenId}";
            return false;
        }

        // 检查心跳超时（而不是 Token 的 ExpiresAt）
        if (this.data.IsTokenExpired)
        {
            error = $"Token expired (heartbeat timeout): last heartbeat at {this.data.LastHeartbeatTime}";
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
            PlayerId = this.data.PlayerId,
            HP = this.data.HP,
            MaxHP = this.data.MaxHP,
            Level = this.data.Level,
            Experience = this.data.Experience,
            Status = this.data.Status,
            LastModifiedAt = this.data.LastModifiedAt,
            CurrentToken = this.data.CurrentToken,
            LastHeartbeatTime = this.data.LastHeartbeatTime,
        };
    }
}
