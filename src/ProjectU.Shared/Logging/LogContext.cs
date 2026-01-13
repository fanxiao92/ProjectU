using Serilog;
using Serilog.Context;

namespace ProjectU.Shared.Logging;

/// <summary>
/// 日志上下文管理器
/// 用于在作用域内添加日志属性（PlayerId, SessionId, TraceId 等）
/// </summary>
public static class LogContext
{
    /// <summary>
    /// 创建玩家上下文，自动添加 PlayerId
    /// </summary>
    public static IDisposable WithPlayer(string playerId)
    {
        return Serilog.Context.LogContext.PushProperty("PlayerId", playerId);
    }

    /// <summary>
    /// 创建会话上下文，自动添加 SessionId
    /// </summary>
    public static IDisposable WithSession(string sessionId)
    {
        return Serilog.Context.LogContext.PushProperty("SessionId", sessionId);
    }

    /// <summary>
    /// 创建链路追踪上下文，自动添加 TraceId
    /// </summary>
    public static IDisposable WithTrace(string traceId)
    {
        return Serilog.Context.LogContext.PushProperty("TraceId", traceId);
    }

    /// <summary>
    /// 创建组合上下文（Trace + Session + Player）
    /// </summary>
    public static IDisposable WithContext(string traceId, string sessionId, string? playerId = null)
    {
        var context = Serilog.Context.LogContext.PushProperty("TraceId", traceId);
        context = Serilog.Context.LogContext.PushProperty("SessionId", sessionId);

        if (!string.IsNullOrEmpty(playerId))
        {
            context = Serilog.Context.LogContext.PushProperty("PlayerId", playerId);
        }

        return context;
    }

    /// <summary>
    /// 创建自定义属性上下文
    /// </summary>
    public static IDisposable WithProperty(string name, object value)
    {
        return Serilog.Context.LogContext.PushProperty(name, value);
    }

    /// <summary>
    /// 创建多个自定义属性上下文
    /// </summary>
    public static IDisposable WithProperties(IEnumerable<KeyValuePair<string, object>> properties)
    {
        IDisposable? context = null;

        foreach (var prop in properties)
        {
            var newContext = Serilog.Context.LogContext.PushProperty(prop.Key, prop.Value);
            context = context == null ? newContext : new CompositeDisposable(context, newContext);
        }

        return context ?? new EmptyDisposable();
    }

    private class CompositeDisposable : IDisposable
    {
        private readonly IDisposable[] _disposables;

        public CompositeDisposable(params IDisposable[] disposables)
        {
            _disposables = disposables;
        }

        public void Dispose()
        {
            foreach (var disposable in _disposables)
            {
                disposable.Dispose();
            }
        }
    }

    private class EmptyDisposable : IDisposable
    {
        public void Dispose() { }
    }
}
