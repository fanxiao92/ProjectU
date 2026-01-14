// <copyright file="TraceIdGenerator.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Shared.Logging;

/// <summary>
/// 链路追踪 ID 生成器
/// 用于生成和追踪整个请求链路的 TraceId.
/// </summary>
public static class TraceIdGenerator
{
    /// <summary>
    /// 生成新的 TraceId
    /// 格式: 时间戳(8) + 机器标识(4) + 随机数(12) = 24 字符
    /// 示例: 20250113a1b2c3d4e5f6g7h8j9.
    /// </summary>
    /// <returns></returns>
    public static string Generate()
    {
        // 时间戳：yyyyMMddHHmmss 的简化版本（取后8位）
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss")[^8..];

        // 机器标识：取 GUID 的前 4 位
        var machineId = Guid.NewGuid().ToString("N")[..4];

        // 随机数：12 位
        var random = Guid.NewGuid().ToString("N")[..12];

        return $"{timestamp}{machineId}{random}";
    }

    /// <summary>
    /// 生成符合 W3C 标准的 TraceId
    /// 格式: 32 个十六进制字符.
    /// </summary>
    /// <returns></returns>
    public static string GenerateW3C()
    {
        return Guid.NewGuid().ToString("N");
    }

    /// <summary>
    /// 验证 TraceId 格式.
    /// </summary>
    /// <returns></returns>
    public static bool IsValid(string? traceId)
    {
        return !string.IsNullOrEmpty(traceId) && traceId.Length >= 16;
    }

    /// <summary>
    /// 从现有 TraceId 生成新的 SpanId（子链路）.
    /// </summary>
    /// <returns></returns>
    public static string GenerateSpanId(string parentTraceId)
    {
        var spanId = Guid.NewGuid().ToString("N")[..8];
        return $"{parentTraceId[..16]}{spanId}";
    }

    /// <summary>
    /// 生成短 TraceId（用于日志中简化显示）.
    /// </summary>
    /// <returns></returns>
    public static string GenerateShort()
    {
        return Guid.NewGuid().ToString("N")[..16];
    }
}
