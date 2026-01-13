using ProjectU.Cluster.Grains.Interfaces;

namespace ProjectU.Game.Services;

/// <summary>
/// 游戏会话观察者实现
/// 接收来自 PlayerGrain 的通知（如踢下线）
/// </summary>
public class GameSessionObserver : IGameSessionObserver
{
    private readonly Action<string> _onKickedOut;
    private readonly Action<DateTime> _onTokenExpiring;

    public GameSessionObserver(
        Action<string> onKickedOut,
        Action<DateTime> onTokenExpiring)
    {
        _onKickedOut = onKickedOut;
        _onTokenExpiring = onTokenExpiring;
    }

    public void OnKickedOut(string reason)
    {
        _onKickedOut(reason);
    }

    public void OnTokenExpiring(DateTime expiresAt)
    {
        _onTokenExpiring(expiresAt);
    }
}
