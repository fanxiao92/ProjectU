# ProjectU

## 项目概述

ProjectU 是一个基于 Microsoft Orleans 构建的分布式游戏系统。系统采用 Actor 模型管理玩家状态，支持多个 Game 实例并发处理玩家操作，通过 Token 机制保证数据一致性。

## 架构说明

### 核心组件

1. **ProjectU.Cluster** (Orleans Silo)
   - 托管 PlayerGrain 负责玩家状态管理和持久化
   - 处理登录冲突和踢下线通知
   - 提供数据验证和一致性保证

2. **ProjectU.Game** (Console 客户端)
   - 处理玩家命令输入 (login, logout, addhp)
   - 本地数据累积和定期 Flush
   - 接收踢下线通知

### 数据一致性机制

- **Token 锁机制**: Token 表示操作权限，拥有有效 Token 的 Game 实例可以操作数据
- **实时踢下线**: 新登录会立即通知旧 Game 实例下线
- **批量 Flush**: 本地累积数据，定期或手动推送到 PlayerGrain

## 代码风格

### C# 命名规范

- **类名**: PascalCase (`PlayerGrain`, `SessionToken`)
- **方法名**: PascalCase (`LoginAsync`, `UpdateHP`)
- **属性名**: PascalCase (`PlayerId`, `CurrentToken`)
- **局部变量**: camelCase (`playerId`, `gameInstanceId`)
- **常量**: PascalCase (`DefaultExpirationMinutes`, `SyncIntervalSeconds`)
- **私有字段**: _camelCase (`_state`, `_logger`)

### 异步方法

- 所有异步方法以 `Async` 后缀结尾
- 使用 `await` 而非 `.Result` 或 `.Wait()`
- 使用 `CancellationToken` 进行长时间运行操作

### 错误处理

```csharp
// 验证参数
if (string.IsNullOrEmpty(playerId))
{
    throw new ArgumentException("PlayerId cannot be empty", nameof(playerId));
}

// 返回结果而非抛出异常（对于业务逻辑）
return new OperationResult
{
    Success = false,
    ErrorMessage = "Token validation failed"
};
```

### 日志记录

```csharp
_logger.LogInformation("Player {PlayerId} logged in from {GameInstance}",
    playerId, gameInstanceId);

_logger.LogWarning("Token validation failed for {PlayerId}: {Reason}",
    playerId, reason);
```

## 开发工作流程

### 构建项目

```bash
# 构建整个解决方案
dotnet build

# 运行 Cluster
dotnet run --project src/ProjectU.Cluster

# 运行 Game 实例
dotnet run --project src/ProjectU.Game
```

### 测试分布式场景

1. 启动 Cluster
2. 启动多个 Game 实例
3. 测试登录冲突（同一玩家登录两次）
4. 测试数据持久化（重启 Cluster）

## Git 工作流程

### 分支命名

- `feature/` - 新功能
- `fix/` - Bug 修复
- `refactor/` - 代码重构

### 提交信息

```
<type>: <description>

# 类型: feat, fix, docs, refactor, test, chore

feat: add PlayerGrain implementation
fix: resolve token validation race condition
docs: update CLAUDE.md with architecture details
```

## 测试指南

### 单元测试

```bash
dotnet test
```

### 手动测试

```bash
# Terminal 1: Cluster
dotnet run --project src/ProjectU.Cluster

# Terminal 2: Game Instance 1
dotnet run --project src/ProjectU.Game
> login player1
> addhp 10

# Terminal 3: Game Instance 2
dotnet run --project src/ProjectU.Game
> login player1  # 应踢掉实例 1
```

## Orleans 最佳实践

1. **Grain 设计**
   - Grain 是单线程的，不需要担心并发
   - 使用持久化状态而非内存状态
   - 避免长时间运行的阻塞操作

2. **Grain 通信**
   - 使用 Grain 引用而非直接实例化
   - 处理网络超时和重试
   - 使用 Observer 模式进行双向通信

3. **状态管理**
   - 使用 `IPersistentState<T>` 进行自动持久化
   - 优先使用 `WriteStateAsync()` 而非手动存储
   - 注意状态版本控制

## 项目结构

```
ProjectU/
├── src/
│   ├── ProjectU.Cluster/          # Orleans Silo
│   │   └── Grains/
│   │       ├── Interfaces/        # Grain 接口
│   │       ├── Models/            # 数据模型
│   │       └── Implementations/   # Grain 实现
│   └── ProjectU.Game/             # Console 客户端
│       ├── Commands/              # 命令处理
│       ├── Services/              # 服务层
│       └── UI/                    # 用户界面
├── .gitignore
├── CLAUDE.md
└── README.md
```
