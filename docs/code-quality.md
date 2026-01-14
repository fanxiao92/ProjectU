# 代码质量工具指南

## 概述

### 工具链组成

本项目使用以下工具确保代码质量：

1. **Husky.NET** (v0.8.0) - Git hooks 自动化
   - pre-commit: 代码格式检查、构建验证、测试执行
   - commit-msg: Conventional Commits 格式验证

2. **代码分析器**
   - SerilogAnalyzer (v0.15.0) - 日志最佳实践
   - StyleCop.Analyzers (v1.2.0-beta.556) - 代码风格
   - Microsoft.CodeAnalysis.NetAnalyzers (v9.0.0) - 通用代码质量
   - SonarAnalyzer.CSharp (v10.3.0.106206) - 高级代码分析

3. **测试框架**
   - xUnit (v2.9.2) - 测试框架
   - Moq (v4.20.72) - Mock 框架
   - FluentAssertions (v6.12.1) - 断言库

4. **自动化格式化** - dotnet format + .editorconfig

### 自动化原理

```
团队成员执行: dotnet build
    ↓
Directory.Build.targets 自动执行
    ↓
├── 检查 dotnet-tools.json → 不存在则安装 husky 工具
└── 检查 .husky/ → 不存在则安装 Git hooks
    ↓
✅ 环境配置完成
```

## 自动化安装

### 首次设置

```bash
# 1. 克隆仓库
git clone <repository-url>
cd ProjectU

# 2. 构建项目（自动安装所有工具）
dotnet build

# 预期输出:
# 📦 Husky.NET 工具已自动安装
# ✅ Husky.NET hooks 已自动安装
# Build succeeded.
```

### 验证安装

```bash
# 验证工具安装
dotnet tool list
# 输出应包含: husky 0.8.0

# 验证 Git hooks
git config --list | grep core.hooksPath
# 输出: core.hooksPath=.husky

# 验证分析器
dotnet build
# 应该成功，无分析器错误
```

### 自动化配置文件

- `Directory.Build.props` - 定义全局 MSBuild 属性和分析器
- `Directory.Build.targets` - 自动化安装 Husky.NET 工具和 hooks
- `.editorconfig` - 代码格式化规则
- `stylecop.json` - StyleCop 分析器配置

## 开发工作流

### 日常开发流程

```
1. 编写代码
   ↓
2. 格式化代码（可选，pre-commit 会自动检查）
   dotnet format
   ↓
3. 运行测试（可选，pre-commit 会自动运行）
   dotnet test
   ↓
4. 提交代码（Git hooks 自动验证）
   git add .
   git commit -m "feat: add new feature"
   ↓
   ✅ 格式检查通过
   ✅ 构建检查通过
   ✅ 测试检查通过
   ✅ Commit message 格式正确
   ↓
5. 推送到远程仓库
   git push origin feature/your-branch
```

### Pre-commit Hook 检查

每次 `git commit` 时自动执行：

1. **代码格式检查**
   ```bash
   dotnet format --verify-no-changes
   ```
   - 检查代码是否符合 .editorconfig 规则
   - 失败则提示运行 `dotnet format` 修复

2. **构建验证**
   ```bash
   dotnet build --no-restore
   ```
   - 确保代码能够成功编译
   - 所有警告都被视为错误（严格模式）

3. **测试执行**
   ```bash
   dotnet test --no-build
   ```
   - 运行所有单元测试
   - 确保新代码没有破坏现有功能

### Commit-msg Hook 验证

验证提交消息格式是否符合 [Conventional Commits](https://www.conventionalcommits.org/)：

```
<type>(<scope>): <description>
```

**允许的类型 (type)**:
- `feat` - 新功能
- `fix` - Bug 修复
- `docs` - 文档变更
- `style` - 代码风格（格式化、缩进等）
- `refactor` - 代码重构
- `perf` - 性能改进
- `test` - 测试相关
- `chore` - 构建/工具链相关
- `build` - 构建系统变更
- `ci` - CI/CD 配置变更
- `revert` - 回退提交

**示例**:
```
feat: add PlayerGrain implementation
fix(auth): resolve token validation race condition
docs: update README with code quality section
refactor(game): simplify command processor logic
test: add unit tests for PlayerSession
```

## 代码格式化

### .editorconfig 规则

项目使用 `.editorconfig` 定义统一的代码格式：

- **缩进**: 4 空格
- **换行符**: LF
- **命名约定**:
  - 类型: PascalCase (`PlayerGrain`, `SessionToken`)
  - 方法: PascalCase (`LoginAsync`, `UpdateHP`)
  - 属性: PascalCase (`PlayerId`, `CurrentToken`)
  - 私有字段: _camelCase (`_state`, `_logger`)
  - 局部变量: camelCase (`playerId`, `gameInstanceId`)
  - 常量: PascalCase (`DefaultExpirationMinutes`, `SyncIntervalSeconds`)

### 格式化命令

```bash
# 格式化所有文件
dotnet format

# 验证格式（不修改文件）
dotnet format --verify-no-changes

# 格式化特定项目
dotnet format src/ProjectU.Game/ProjectU.Game.csproj
```

### IDE 集成

- **Visual Studio**: 支持 .editorconfig，自动格式化
- **VS Code**: 安装 EditorConfig 插件
- **Rider**: 内置支持

## 代码分析器

### SerilogAnalyzer

**用途**: 确保日志使用正确的结构化格式

**常见错误**:

❌ **错误** (Serilog004):
```csharp
Log.Information("User: " + userName);
```

✅ **正确**:
```csharp
Log.Information("User: {UserName}", userName);
```

❌ **错误** (位置参数):
```csharp
Log.Information("Player {0} logged in at {1}", playerId, DateTime.Now);
```

✅ **正确** (命名参数):
```csharp
Log.Information("Player {PlayerId} logged in at {Timestamp}", playerId, DateTime.Now);
```

### StyleCop.Analyzers

**用途**: 强制执行一致的代码风格和文档注释

**关键规则**:
- SA1200: using 语句应在命名空间外
- SA1600: 公开元素应有 XML 文档注释
- SA1309: 字段命名（已配置为允许 _camelCase）

### NetAnalyzers

**用途**: 通用 .NET 代码质量规则

**常见规则**:
- CA1062: 验证参数非空
- CA2007: 考虑调用 ConfigureAwait
- CA1822: 成员可以标记为 static

### SonarAnalyzer.CSharp

**用途**: 高级代码质量分析

**关键规则**:
- S1118: 工具类不应有公共构造函数
- S2325: 私有方法未使用
- S1854: 死代码

## 故障排除

### Pre-commit Hook 失败

#### 问题: 代码格式检查失败

```
❌ 代码格式问题检测到。运行 'dotnet format' 修复。
```

**解决方案**:
```bash
dotnet format
git add .
git commit -m "..."
```

#### 问题: 构建失败

```
❌ 构建失败。请修复编译错误。
```

**解决方案**:
```bash
# 查看详细错误
dotnet build

# 修复错误后再次提交
git commit -m "..."
```

#### 问题: 测试失败

```
⚠️ 测试失败。请检查测试结果。
```

**解决方案**:
```bash
# 运行测试查看详细输出
dotnet test --verbosity normal

# 修复失败的测试
git commit -m "..."
```

### 绕过 Hooks（仅紧急情况）

```bash
git commit --no-verify -m "emergency fix"
```

**⚠️ 警告**: 仅在紧急情况下使用，绕过 hooks 可能导致低质量代码进入仓库。

### 分析器警告处理

#### 查看警告

IDE 会实时显示分析器警告，包括：
- 警告代码（如 CA1062, Serilog004）
- 描述
- 建议的修复方法

#### 抑制警告

如果确实需要抑制某个警告，使用 `#pragma warning disable`：

```csharp
#pragma warning disable CA1062
// 代码...
#pragma warning restore CA1062
```

**⚠️ 注意**: 抑制警告应该是个例外，非常谨慎使用。

### 工具安装问题

#### Husky.NET 工具未安装

**问题**: `dotnet: command not found` 或 `Husky.NET 命令不存在`

**解决方案**:
```bash
# 手动安装
dotnet tool install --local husky

# 验证
dotnet tool list
```

#### Git Hooks 未安装

**问题**: Git hooks 未触发

**解决方案**:
```bash
# 手动安装
dotnet husky install

# 验证
git config --list | grep core.hooksPath
```

## 测试

### 运行测试

```bash
# 运行所有测试
dotnet test

# 运行特定测试项目
dotnet test tests/ProjectU.Shared.Tests

# 运行特定测试方法
dotnet test --filter "TestMethodName"

# 详细输出
dotnet test --verbosity normal
```

### 代码覆盖率

```bash
# 收集代码覆盖率
dotnet test --collect:"XPlat Code Coverage"

# 生成覆盖率报告
reportgenerator -reports:**/coverage.cobertura.xml -targetdir:coverage-report
```

### 编写测试的最佳实践

#### 1. 测试命名

```csharp
public class PlayerGrainTests
{
    [Fact]
    public async Task LoginAsync_ValidPlayer_ReturnsToken()
    {
        // Arrange & Act & Assert
    }

    [Theory]
    [InlineData("player1")]
    [InlineData("player2")]
    public void PlayerId_ShouldBeValid(string playerId)
    {
        // Arrange & Act & Assert
    }
}
```

#### 2. 使用 Moq 模拟依赖

```csharp
[Fact]
public async Task LogoutAsync_ValidToken_Succeeds()
{
    // Arrange
    var mockGrain = new Mock<IPlayerGrain>();
    var token = new SessionToken("player1", Guid.NewGuid(), DateTime.UtcNow.AddMinutes(30));

    // Act
    await mockGrain.Object.LogoutAsync(token);

    // Assert
    mockGrain.Verify(g => g.LogoutAsync(token), Times.Once);
}
```

#### 3. 使用 FluentAssertions

```csharp
[Fact]
public void PlayerData_DefaultValues_ShouldBeCorrect()
{
    // Arrange & Act
    var data = new PlayerData();

    // Assert
    data.HP.Should().Be(100);
    data.MaxHP.Should().Be(100);
    data.Status.Should().Be("Active");
}
```

## 最佳实践

### 1. 提交前工作流

```bash
# 1. 拉取最新代码
git pull origin main

# 2. 创建功能分支
git checkout -b feature/your-feature

# 3. 开发并测试
dotnet format
dotnet test

# 4. 提交代码
git add .
git commit -m "feat: add your feature"

# 5. 推送到远程
git push origin feature/your-feature
```

### 2. 代码审查清单

在提交 Pull Request 前检查：

- [ ] 代码已格式化 (`dotnet format`)
- [ ] 所有测试通过 (`dotnet test`)
- [ ] 无分析器警告 (`dotnet build`)
- [ ] Commit message 符合规范
- [ ] 已更新相关文档（如需要）
- [ ] 代码覆盖率没有降低

### 3. 日志最佳实践

✅ **好的实践**:
```csharp
_logger.LogInformation(
    "[PlayerGrain] Player {PlayerId} logged in successfully. Token: {TokenId}, Expires: {ExpiresAt}",
    playerId, token.TokenId, token.ExpiresAt);

_logger.LogWarning(
    "[PlayerGrain] Token validation failed for {PlayerId}: {Error}",
    playerId, error);

// 使用追踪上下文
using (TraceContextExtensions.InjectFromRequestContext())
{
    _logger.LogInformation("[PlayerGrain] Activating grain for player: {PlayerId}", playerId);
}
```

❌ **避免的实践**:
```csharp
// 字符串拼接
Log.Information("Player " + playerId + " logged in");

// 位置参数
Log.Information("Player {0} logged in at {1}", playerId, DateTime.Now);

// 混合格式化
Log.Information(string.Format("Player {0} logged in", playerId));
```

### 4. 性能考虑

- 在构建时运行分析器（已配置）
- Pre-commit hooks 只运行必要的检查
- 格式化验证使用 `--verify-no-changes`（快速失败）
- 测试使用 `--no-build` 避免重复构建

## 参考资源

- [Conventional Commits](https://www.conventionalcommits.org/)
- [.NET EditorConfig](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules)
- [Serilog Best Practices](https://github.com/serilog/serilog/wiki/Best-Practices)
- [Husky.NET Documentation](https://alirezanet.github.io/Husky.Net/)
- [Orleans Documentation](https://learn.microsoft.com/en-us/dotnet/orleans/)
