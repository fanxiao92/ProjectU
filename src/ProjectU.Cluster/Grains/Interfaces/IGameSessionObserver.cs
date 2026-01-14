// <copyright file="IGameSessionObserver.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Cluster.Grains.Interfaces;

using Orleans;

/// <summary>
/// 游戏会话观察者接口
/// Game 实例实现此接口以接收来自 PlayerGrain 的通知（如踢下线）.
/// </summary>
public interface IGameSessionObserver : IGrainObserver
{
    /// <summary>
    /// 当有新登录时，旧的 Game 实例会被通知踢下线.
    /// </summary>
    /// <param name="reason">踢下线的原因.</param>
    void OnKickedOut(string reason);

    /// <summary>
    /// Token 即将过期通知.
    /// </summary>
    /// <param name="expiresAt">过期时间.</param>
    void OnTokenExpiring(DateTime expiresAt);
}
