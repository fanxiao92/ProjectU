// <copyright file="IPlayerGrain.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Interfaces;

using Orleans;
using ProjectU.Cluster.Grains.Models;

/// <summary>
/// 玩家 Grain 接口
/// 负责玩家状态管理和持久化.
/// </summary>
public interface IPlayerGrain : IGrainWithStringKey
{
    /// <summary>
    /// 玩家登录
    /// 如果玩家已在其他 Game 实例登录，会通知旧实例下线.
    /// </summary>
    /// <param name="gameInstanceId">Game 实例 ID.</param>
    /// <param name="observer">观察者引用，用于接收踢下线通知.</param>
    /// <returns>登录结果，包含 token 和初始数据.</returns>
    Task<LoginResult> LoginAsync(string gameInstanceId, IGameSessionObserver? observer = null);

    /// <summary>
    /// 玩家登出.
    /// </summary>
    /// <param name="token">会话令牌.</param>
    /// <returns><placeholder>A <see cref="Task"/> representing the asynchronous operation.</placeholder></returns>
    Task LogoutAsync(SessionToken token);

    /// <summary>
    /// Flush 本地数据到服务器
    /// Game 实例定期调用此方法将累积的数据推送到服务器.
    /// </summary>
    /// <param name="token">会话令牌.</param>
    /// <param name="data">本地累积的游戏数据.</param>
    /// <returns>Flush 结果，包含服务器端最新数据.</returns>
    Task<FlushResult> FlushDataAsync(SessionToken token, PlayerData data);

    /// <summary>
    /// 获取当前玩家数据（不验证 token，用于调试）.
    /// </summary>
    /// <returns><placeholder>A <see cref="Task"/> representing the asynchronous operation.</placeholder></returns>
    Task<PlayerData> GetDataAsync();

    /// <summary>
    /// 心跳检测，保持 token 有效.
    /// </summary>
    /// <param name="token">会话令牌.</param>
    /// <returns>Token 是否仍然有效.</returns>
    Task<bool> HeartbeatAsync(SessionToken token);
}
