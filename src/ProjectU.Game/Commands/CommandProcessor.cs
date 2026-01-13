using ProjectU.Game.Services;

namespace ProjectU.Game.Commands;

/// <summary>
/// 命令处理器
/// </summary>
public class CommandProcessor
{
    private readonly PlayerSession _session;

    public CommandProcessor(PlayerSession session)
    {
        _session = session;
    }

    public async Task ProcessAsync(string command)
    {
        var parts = command.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return;
        }

        var cmd = parts[0].ToLower();
        var args = parts.Skip(1).ToArray();

        switch (cmd)
        {
            case "login":
                await HandleLogin(args);
                break;
            case "logout":
                await HandleLogout();
                break;
            case "addhp":
                await HandleAddHP(args);
                break;
            case "help":
                ShowHelp();
                break;
            case "status":
                ShowStatus();
                break;
            case "flush":
                await HandleFlush();
                break;
            default:
                Console.WriteLine($"Unknown command: {cmd}. Type 'help' for available commands.");
                break;
        }
    }

    private async Task HandleLogin(string[] args)
    {
        if (_session.IsLoggedIn)
        {
            Console.WriteLine("You are already logged in. Logout first.");
            return;
        }

        if (args.Length == 0)
        {
            Console.WriteLine("Usage: login <playerId>");
            return;
        }

        var playerId = args[0];
        Console.WriteLine($"Logging in as {playerId}...");

        var success = await _session.LoginAsync(playerId);
        if (success)
        {
            Console.WriteLine($"Logged in successfully! Welcome, {playerId}!");
        }
    }

    private async Task HandleLogout()
    {
        if (!_session.IsLoggedIn)
        {
            Console.WriteLine("You are not logged in.");
            return;
        }

        await _session.LogoutAsync();
        Console.WriteLine("Logged out successfully.");
    }

    private async Task HandleAddHP(string[] args)
    {
        if (!_session.IsLoggedIn)
        {
            Console.WriteLine("You must login first.");
            return;
        }

        if (args.Length == 0 || !int.TryParse(args[0], out var value))
        {
            Console.WriteLine("Usage: addhp <value>");
            return;
        }

        _session.ModifyHP(value);
        Console.WriteLine($"HP {(value >= 0 ? "increased" : "decreased")} by {Math.Abs(value)}. Current HP: {_session.LocalData.HP}");

        // 自动 flush
        await _session.ManualFlushAsync();
    }

    private async Task HandleFlush()
    {
        if (!_session.IsLoggedIn)
        {
            Console.WriteLine("You must login first.");
            return;
        }

        Console.WriteLine("Flushing data to server...");
        await _session.ManualFlushAsync();
        Console.WriteLine("Flush completed.");
    }

    private void ShowStatus()
    {
        if (!_session.IsLoggedIn)
        {
            Console.WriteLine("You are not logged in.");
            return;
        }

        var data = _session.LocalData;
        Console.WriteLine($"\n=== Player Status ===");
        Console.WriteLine($"Player ID: {data.PlayerId}");
        Console.WriteLine($"HP: {data.HP}/{data.MaxHP}");
        Console.WriteLine($"Level: {data.Level}");
        Console.WriteLine($"Experience: {data.Experience}");
        Console.WriteLine($"Status: {data.Status}");
        Console.WriteLine($"Token Expires: {_session.Token?.ExpiresAt.ToLocalTime()}");
        Console.WriteLine("=====================\n");
    }

    private void ShowHelp()
    {
        Console.WriteLine("\n=== Available Commands ===");
        Console.WriteLine("login <playerId>   - Login as a player");
        Console.WriteLine("logout             - Logout current player");
        Console.WriteLine("addhp <value>      - Add or subtract HP (can be negative)");
        Console.WriteLine("status             - Show current player status");
        Console.WriteLine("flush              - Manually flush data to server");
        Console.WriteLine("help               - Show this help message");
        Console.WriteLine("=========================\n");
    }
}
