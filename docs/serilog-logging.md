# Serilog 日志系统实现

## 概述

项目已集成 Serilog 日志系统，替换了原有的 Console.WriteLine，支持结构化日志、上下文属性、链路追踪和异步文件写入。

## 核心功能

### 1. 结构化日志

使用 Serilog 的结构化日志格式：

```csharp
Log.Information("Player {PlayerId} logged in successfully", playerId);
Log.Warning("Token validation failed for player {PlayerId}: {Error}", playerId, error);
Log.Error(ex, "Login error occurred");
```

### 2. 日志上下文

通过 `LogContext` 自动添加上下文属性：

```csharp
// 自动添加 PlayerId 到所有日志
using (LogContext.WithPlayer(playerId))
{
    Log.Information("This log includes PlayerId");
    Log.Warning("This also includes PlayerId");
}
```

### 3. 链路追踪

每个命令生成唯一的 TraceId，支持端到端追踪：

```csharp
// Program.cs 中自动为每个命令生成 TraceId
using (LogContext.WithTrace(TraceIdGenerator.Generate()))
{
    await processor.ProcessAsync(input);
}
```

**日志输出示例**：
```json
{
  "@t": "2025-01-13T10:30:00.123Z",
  "@m": "Information",
  "@mt": "Player logged in successfully",
  "TraceId": "1130a1b2c3d4e5f6g7h8j9k",
  "PlayerId": "player1",
  "SessionId": "GameInstance_a1b2c3d4",
  "Application": "ProjectU.Game"
}
```

### 4. 异步日志写入

使用 Serilog.Sinks.Async 进行异步日志写入，避免阻塞主线程：

```json
{
  "WriteTo": [
    {
      "Name": "Async",
      "Args": {
        "configure": [
          {
            "Name": "File",
            "Args": {
              "path": "logs/game-.log",
              "formatter": {
                "type": "Serilog.Formatting.Compact.CompactJsonFormatter"
              }
            }
          }
        ]
      }
    }
  ]
}
```

### 5. JSON 格式输出

使用 Compact JSON 格式（ELF 兼容）：

```json
{"@t":"2025-01-13T10:30:00.123Z","@m":"Information","PlayerId":"player1","Message":"Login successful"}
```

## 配置文件

### Cluster 配置 (`LoggingConfig.json`)

```json
{
  "Serilog": {
    "Using": ["Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.Async"],
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Orleans": "Information",
        "ProjectU": "Debug"
      }
    },
    "WriteTo": [
      {
        "Name": "Console",
        "Args": {
          "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] [{TraceId}] [{PlayerId}] {Message:lj}{NewLine}{Exception}"
        }
      },
      {
        "Name": "Async",
        "Args": {
          "configure": [
            {
              "Name": "File",
              "Args": {
                "path": "logs/cluster-.log",
                "rollingInterval": "Day",
                "formatter": "Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact",
                "retainedFileCountLimit": 30
              }
            }
          ]
        }
      }
    ],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"]
  }
}
```

## 上下文属性

### SessionId

Game 实例级别的上下文，整个 Game 进程生命周期内固定：

```csharp
// Program.cs
var sessionId = $"GameInstance_{Guid.NewGuid().ToString()[..8]}";
Log.Logger = new LoggerConfiguration()
    .Enrich.WithProperty("SessionId", sessionId)
    .CreateLogger();
```

### PlayerId

玩家级别的上下文，登录后自动添加到所有相关日志：

```csharp
using (LogContext.WithPlayer(playerId))
{
    // 此处所有日志都包含 PlayerId
}
```

### TraceId

命令级别的上下文，每个命令唯一，用于链路追踪：

```csharp
using (LogContext.WithTrace(traceId))
{
    // 处理命令，所有日志都包含 TraceId
}
```

## 日志级别

| 级别 | 用途 | 示例 |
|------|------|------|
| Verbose | 详细调试信息 | "Heartbeat sent successfully" |
| Debug | 调试信息 | "HP modified by {Delta}" |
| Information | 一般信息 | "Player logged in successfully" |
| Warning | 警告 | "Token validation failed" |
| Error | 错误 | "Login error occurred" |
| Fatal | 致命错误 | "Application start-up failed" |

## 日志文件

### 文件命名

- **Cluster**: `logs/cluster-20250113.log` (按日期滚动)
- **Game**: `logs/game-20250113.log`

### 文件保留

- 保留最近 30 天的日志
- 单个文件最大 100 MB
- 超过大小自动滚动

## 示例日志

### 登录流程

```json
{"@t":"2025-01-13T10:30:00.123Z","@m":"Information","@mt":"Processing command: {Command} {Args}","Command":"login","Args":"player1","TraceId":"1130a1b2c3d4e5f6g7h8j9k","SessionId":"GameInstance_a1b2c3d4"}

{"@t":"2025-01-13T10:30:00.234Z","@m":"Information","@mt":"Player attempting to login from GameInstance {GameInstanceId}","GameInstanceId":"GameInstance_a1b2c3d4","PlayerId":"player1","TraceId":"1130a1b2c3d4e5f6g7h8j9k","SessionId":"GameInstance_a1b2c3d4"}

{"@t":"2025-01-13T10:30:00.345Z","@m":"Information","@mt":"Login successful. Token: {TokenId}, HP: {HP}","TokenId":"a1b2c3d4","HP":100,"PlayerId":"player1","TraceId":"1130a1b2c3d4e5f6g7h8j9k","SessionId":"GameInstance_a1b2c3d4"}
```

### 心跳续期

```json
{"@t":"2025-01-13T10:30:30.000Z","@m":"Debug","@mt":"Heartbeat sent successfully","PlayerId":"player1","SessionId":"GameInstance_a1b2c3d4"}
```

## TraceId 生成策略

### 格式

```
TraceId = 时间戳(8) + 机器标识(4) + 随机数(12) = 24 字符
```

### 示例

```
1130a1b2c3d4e5f6g7h8j9k10
│    │    │
│    │    └─ 12 位随机数
│    └─────── 4 位机器标识
└──────────── 8 位时间戳
```

## 查询日志

### 通过 TraceId 查询整条链路

```bash
# Linux/Mac
grep "TraceId:1130a1b2c3d4e5f6g7h8j9k" logs/*.log

# Windows PowerShell
Select-String -Path "logs\*.log" -Pattern "TraceId:1130a1b2c3d4e5f6g7h8j9k"
```

### 通过 PlayerId 查询玩家日志

```bash
grep "PlayerId:player1" logs/*.log
```

### 通过 SessionId 查询 Game 实例日志

```bash
grep "SessionId:GameInstance_a1b2c3d4" logs/*.log
```

## 最佳实践

1. **使用结构化日志**
   ```csharp
   // ✓ 好的做法
   Log.Information("Player {PlayerId} logged in", playerId);

   // ✗ 避免
   Log.Information($"Player {playerId} logged in");
   ```

2. **使用 LogContext 管理上下文**
   ```csharp
   // ✓ 好的做法
   using (LogContext.WithPlayer(playerId))
   {
       Log.Information("Performing action");
   }

   // ✗ 避免
   Log.Information("Performing action for {PlayerId}", playerId);
   ```

3. **异常日志包含上下文**
   ```csharp
   Log.Error(ex, "Failed to login player {PlayerId}", playerId);
   ```

## 性能考虑

1. **异步写入**：使用 Serilog.Sinks.Async 不阻塞主线程
2. **日志级别**：生产环境使用 Information 级别
3. **文件滚动**：按日期滚动，避免单个文件过大
4. **上下文切换**：LogContext 使用 `IDisposable`，及时释放

## 下一步

- [ ] 集成 Elasticsearch/EFK 进行日志聚合
- [ ] 添加 Serilog.Sinks.Elasticsearch 直接写入 ES
- [ ] 集成 OpenTelemetry 进行分布式追踪
- [ ] 添加性能日志（响应时间、吞吐量）
