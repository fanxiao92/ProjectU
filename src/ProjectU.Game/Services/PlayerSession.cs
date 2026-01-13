using Orleans;
using ProjectU.Cluster.Grains.Interfaces;
using ProjectU.Cluster.Grains.Models;

namespace ProjectU.Game.Services;

/// <summary>
/// 玩家会话管理
/// 负责本地数据累积、心跳续期和与 PlayerGrain 的交互
/// </summary>
public class PlayerSession
{
    private readonly IClusterClient _clusterClient;
    private readonly Action<PlayerData> _onDataUpdated;
    private readonly Action _onKickedOut;

    private IPlayerGrain? _playerGrain;
    private SessionToken? _token;
    private PlayerData _localData = new();
    private readonly string _gameInstanceId;

    // 定时器
    private readonly Timer _flushTimer;
    private readonly Timer _heartbeatTimer;

    // 间隔配置
    private const int FlushIntervalSeconds = 10;      // 数据刷新间隔
    private const int HeartbeatIntervalSeconds = 30;  // 心跳间隔（应小于服务器端的 2 分钟超时）

    public string? PlayerId => _token?.PlayerId;
    public bool IsLoggedIn => _token != null;
    public PlayerData LocalData => _localData;
    public SessionToken? Token => _token;

    public PlayerSession(
        IClusterClient clusterClient,
        string gameInstanceId,
        Action<PlayerData> onDataUpdated,
        Action onKickedOut)
    {
        _clusterClient = clusterClient;
        _gameInstanceId = gameInstanceId;
        _onDataUpdated = onDataUpdated;
        _onKickedOut = onKickedOut;

        // 启动定时 Flush（每 10 秒）
        _flushTimer = new Timer(async _ => await FlushDataAsync(), null,
            TimeSpan.FromSeconds(FlushIntervalSeconds),
            TimeSpan.FromSeconds(FlushIntervalSeconds));

        // 启动定时心跳（每 30 秒，应小于服务器端的 2 分钟超时）
        _heartbeatTimer = new Timer(async _ => await SendHeartbeatAsync(), null,
            TimeSpan.FromSeconds(HeartbeatIntervalSeconds),
            TimeSpan.FromSeconds(HeartbeatIntervalSeconds));
    }

    /// <summary>
    /// 登录玩家
    /// </summary>
    public async Task<bool> LoginAsync(string playerId)
    {
        try
        {
            _playerGrain = _clusterClient.GetGrain<IPlayerGrain>(playerId);

            // 创建观察者
            var observer = new GameSessionObserver(
                onKickedOut: (reason) =>
                {
                    Console.WriteLine($"\n[!] You have been kicked out: {reason}");
                    Console.Write("> ");
                    _onKickedOut();
                },
                onTokenExpiring: (expiresAt) =>
                {
                    Console.WriteLine($"\n[!] Token expiring at: {expiresAt}");
                    Console.Write("> ");
                }
            );

            var observerRef = _clusterClient.CreateObjectReference<IGameSessionObserver>(observer);

            var result = await _playerGrain.LoginAsync(_gameInstanceId, observerRef);

            if (result.Success && result.Token != null && result.InitialData != null)
            {
                _token = result.Token;
                _localData = result.InitialData;
                _onDataUpdated(_localData);

                Console.WriteLine($"Token issued: {_token.TokenId.ToString()[..8]}...");
                Console.WriteLine($"Heartbeat interval: {HeartbeatIntervalSeconds}s");

                return true;
            }

            Console.WriteLine($"Login failed: {result.Message}");
            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Login error: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// 登出
    /// </summary>
    public async Task LogoutAsync()
    {
        if (_token != null && _playerGrain != null)
        {
            try
            {
                await _playerGrain.LogoutAsync(_token);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Logout error: {ex.Message}");
            }
        }

        _token = null;
        _playerGrain = null;
        _localData = new PlayerData();
    }

    /// <summary>
    /// 修改 HP（本地立即更新，稍后 flush）
    /// </summary>
    public void ModifyHP(int delta)
    {
        _localData.HP += delta;
        _localData.HP = Math.Clamp(_localData.HP, 0, _localData.MaxHP);
        _localData.LastModifiedAt = DateTime.UtcNow;
        _onDataUpdated(_localData);
    }

    /// <summary>
    /// 发送心跳（续期 Token）
    /// </summary>
    private async Task SendHeartbeatAsync()
    {
        if (!IsLoggedIn || _token == null || _playerGrain == null)
        {
            return;
        }

        try
        {
            var isValid = await _playerGrain.HeartbeatAsync(_token);

            if (!isValid)
            {
                Console.WriteLine("\n[!] Heartbeat failed - token may be invalid");
                Console.Write("> ");
                await LogoutAsync();
            }
            else
            {
                // 可选：显示心跳成功（调试用）
                // Console.WriteLine($"[DEBUG] Heartbeat sent at {DateTime.Now:HH:mm:ss}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[!] Heartbeat error: {ex.Message}");
            Console.Write("> ");
        }
    }

    /// <summary>
    /// 定时 Flush 数据到服务器
    /// </summary>
    private async Task FlushDataAsync()
    {
        if (!IsLoggedIn || _token == null || _playerGrain == null)
        {
            return;
        }

        try
        {
            var result = await _playerGrain.FlushDataAsync(_token, _localData);

            if (result.Success && result.ServerData != null)
            {
                _localData = result.ServerData;
                _onDataUpdated(_localData);
            }
            else if (result.TokenInvalid)
            {
                Console.WriteLine("\n[!] Token invalid or expired, please login again");
                Console.Write("> ");
                await LogoutAsync();
            }
            else if (result.KickedOut)
            {
                Console.WriteLine($"\n[!] {result.Message}");
                Console.Write("> ");
                await LogoutAsync();
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n[!] Flush error: {ex.Message}");
            Console.Write("> ");
        }
    }

    /// <summary>
    /// 手动 Flush 数据
    /// </summary>
    public async Task ManualFlushAsync()
    {
        await FlushDataAsync();
    }

    public void Dispose()
    {
        _flushTimer?.Dispose();
        _heartbeatTimer?.Dispose();
    }
}
