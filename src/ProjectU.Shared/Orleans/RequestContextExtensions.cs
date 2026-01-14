// <copyright file="RequestContextExtensions.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

using Orleans.Runtime;
using Serilog.Context;

namespace ProjectU.Shared.Orleans;

/// <summary>
/// Orleans RequestContext 集成，实现透明的链路追踪传播
/// 类似 gRPC Metadata，追踪上下文自动跨 Grain 调用传播.
/// </summary>
public static class TraceContextExtensions
{
    private const string TraceIdKey = "TraceId";
    private const string SessionIdKey = "SessionId";
    private const string PlayerIdKey = "PlayerId";

    /// <summary>
    /// 设置 Orleans RequestContext 并自动传播到 Serilog LogContext
    /// RequestContext 会自动跨 Grain 调用传播，无需手动传递.
    /// </summary>
    /// <param name="traceId">链路追踪 ID.</param>
    /// <param name="sessionId">会话 ID（Game 实例级别）.</param>
    /// <param name="playerId">玩家 ID（可选）.</param>
    /// <returns>用于清理资源的 IDisposable.</returns>
    public static IDisposable SetRequestContext(
        string traceId,
        string sessionId,
        string? playerId = null)
    {
        // 设置 Orleans RequestContext（自动跨 Grain 调用传播）
        // 这是 Orleans 内置的请求上下文机制，类似 gRPC 的 metadata
        RequestContext.Set(TraceIdKey, traceId);
        RequestContext.Set(SessionIdKey, sessionId);

        if (!string.IsNullOrEmpty(playerId))
        {
            RequestContext.Set(PlayerIdKey, playerId);
        }

        // 同时设置 Serilog LogContext（用于日志输出）
        // LogContext 不会自动传播，所以需要同时设置
        var logContext = LogContext.PushProperty(TraceIdKey, traceId);
        logContext = LogContext.PushProperty(SessionIdKey, sessionId);

        if (!string.IsNullOrEmpty(playerId))
        {
            logContext = LogContext.PushProperty(PlayerIdKey, playerId);
        }

        return logContext;
    }

    /// <summary>
    /// 从 Orleans RequestContext 获取追踪信息并注入到日志上下文
    /// 用于 Grain 端自动提取客户端传递的追踪信息.
    /// </summary>
    /// <returns>用于清理资源的 IDisposable.</returns>
    public static IDisposable InjectFromRequestContext()
    {
        var traceId = RequestContext.Get(TraceIdKey) as string;
        var sessionId = RequestContext.Get(SessionIdKey) as string;
        var playerId = RequestContext.Get(PlayerIdKey) as string;

        // 将 Orleans RequestContext 中的值注入到 Serilog LogContext
        // 这样 Grain 中的日志会自动包含追踪信息
        IDisposable? logContext = null;
        if (traceId != null)
        {
            logContext = LogContext.PushProperty(TraceIdKey, traceId);
        }

        if (sessionId != null)
        {
            var temp = LogContext.PushProperty(SessionIdKey, sessionId);
            logContext = logContext ?? temp;
        }

        if (playerId != null)
        {
            var temp = LogContext.PushProperty(PlayerIdKey, playerId);
            logContext = logContext ?? temp;
        }

        // 返回空 disposable，因为 RequestContext 由 Orleans 管理
        // LogContext 的清理由返回的 IDisposable 负责
        return logContext ?? NullDisposable.Instance;
    }

    /// <summary>
    /// 获取当前请求的 TraceId.
    /// </summary>
    /// <returns></returns>
    public static string? GetTraceId() => RequestContext.Get(TraceIdKey) as string;

    /// <summary>
    /// 获取当前请求的 SessionId.
    /// </summary>
    /// <returns></returns>
    public static string? GetSessionId() => RequestContext.Get(SessionIdKey) as string;

    /// <summary>
    /// 获取当前请求的 PlayerId.
    /// </summary>
    /// <returns></returns>
    public static string? GetPlayerId() => RequestContext.Get(PlayerIdKey) as string;

    /// <summary>
    /// 空的 IDisposable，用于不需要清理的场景.
    /// </summary>
    private class NullDisposable : IDisposable
    {
        public static readonly NullDisposable Instance = new NullDisposable();

        public void Dispose()
        {
        }
    }
}
