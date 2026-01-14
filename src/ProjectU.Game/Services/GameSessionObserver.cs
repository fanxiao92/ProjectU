// <copyright file="GameSessionObserver.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Game.Services;

using ProjectU.Cluster.Grains.Interfaces;

/// <summary>
/// 游戏会话观察者实现
/// 接收来自 PlayerGrain 的通知（如踢下线）.
/// </summary>
public class GameSessionObserver : IGameSessionObserver
{
    private readonly Action<string> _onKickedOut;
    private readonly Action<DateTime> _onTokenExpiring;

    public GameSessionObserver(
        Action<string> onKickedOut,
        Action<DateTime> onTokenExpiring)
    {
        this._onKickedOut = onKickedOut;
        this._onTokenExpiring = onTokenExpiring;
    }

    /// <inheritdoc/>
    public void OnKickedOut(string reason)
    {
        this._onKickedOut(reason);
    }

    /// <inheritdoc/>
    public void OnTokenExpiring(DateTime expiresAt)
    {
        this._onTokenExpiring(expiresAt);
    }
}
