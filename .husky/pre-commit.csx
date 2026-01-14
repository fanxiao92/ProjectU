#!/usr/bin/env dotnet-script
Console.WriteLine("🔍 Running pre-commit checks...");

// 运行 dotnet format 验证代码格式
Console.WriteLine("📝 Checking code formatting...");
var formatResult = await ExecuteCommandAsync("dotnet", "format --verify-no-changes --verbosity diagnostic");
if (formatResult != 0)
{
    Console.WriteLine("❌ 代码格式问题检测到。运行 'dotnet format' 修复。");
    Console.WriteLine("");
    Console.WriteLine("提示: 要绕过此检查，使用: git commit --no-verify");
    Environment.Exit(1);
}

// 构建解决方案确保编译通过
Console.WriteLine("🔨 Building solution...");
var buildResult = await ExecuteCommandAsync("dotnet", "build --no-restore --verbosity quiet");
if (buildResult != 0)
{
    Console.WriteLine("❌ 构建失败。请修复编译错误。");
    Console.WriteLine("");
    Console.WriteLine("提示: 要绕过此检查，使用: git commit --no-verify");
    Environment.Exit(1);
}

// 运行单元测试
if (Directory.Exists("tests"))
{
    Console.WriteLine("🧪 Running tests...");
    var testResult = await ExecuteCommandAsync("dotnet", "test --no-build --verbosity normal --logger \"console;verbosity=detailed\"");
    if (testResult != 0)
    {
        Console.WriteLine("⚠️  测试失败。请检查测试结果。");
        Console.WriteLine("");
        Console.WriteLine("提示: 要绕过此检查，使用: git commit --no-verify");
        Environment.Exit(1);
    }
}

Console.WriteLine("✅ 所有预提交检查通过！");

static async Task<int> ExecuteCommandAsync(string command, string args)
{
    var process = new System.Diagnostics.Process
    {
        StartInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = command,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        }
    };

    process.Start();
    await process.WaitForExitAsync();
    return process.ExitCode;
}
