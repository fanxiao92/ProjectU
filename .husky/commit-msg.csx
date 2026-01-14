#!/usr/bin/env dotnet-script
using System.Text.RegularExpressions;

var args = Args.ToArray();
var commitMsgFile = args.Length > 0 ? args[0] : "";

if (string.IsNullOrEmpty(commitMsgFile))
{
    Console.WriteLine("❌ No commit message file provided");
    Environment.Exit(1);
}

var commitMsg = await File.ReadAllTextAsync(commitMsgFile);

// Conventional Commits 格式模式
// 格式: <type>(<scope>): <description>
// 类型: feat, fix, docs, style, refactor, perf, test, chore, build, ci, revert
var pattern = @"^(feat|fix|docs|style|refactor|perf|test|chore|build|ci|revert)(\(.+\))?\: .{1,}";
var regex = new Regex(pattern, RegexOptions.Multiline);

if (!regex.IsMatch(commitMsg))
{
    Console.WriteLine("❌ 无效的提交消息格式！");
    Console.WriteLine("");
    Console.WriteLine("提交消息必须遵循 Conventional Commits 格式:");
    Console.WriteLine("  <type>(<scope>): <description>");
    Console.WriteLine("");
    Console.WriteLine("示例:");
    Console.WriteLine("  feat: add PlayerGrain implementation");
    Console.WriteLine("  fix(auth): resolve token validation race condition");
    Console.WriteLine("  docs: update CLAUDE.md with architecture details");
    Console.WriteLine("  refactor(game): simplify command processor logic");
    Console.WriteLine("  test: add unit tests for PlayerSession");
    Console.WriteLine("");
    Console.WriteLine("允许的类型 (type):");
    Console.WriteLine("  feat     - 新功能");
    Console.WriteLine("  fix      - Bug 修复");
    Console.WriteLine("  docs     - 文档变更");
    Console.WriteLine("  style    - 代码风格（格式化、缩进等）");
    Console.WriteLine("  refactor - 代码重构");
    Console.WriteLine("  perf     - 性能改进");
    Console.WriteLine("  test     - 测试相关");
    Console.WriteLine("  chore    - 构建/工具链相关");
    Console.WriteLine("  build    - 构建系统变更");
    Console.WriteLine("  ci       - CI/CD 配置变更");
    Console.WriteLine("  revert   - 回退提交");
    Console.WriteLine("");
    Console.WriteLine("提示: 要绕过此检查，使用: git commit --no-verify");
    Environment.Exit(1);
}

Console.WriteLine("✅ 提交消息格式验证通过！");
