// <copyright file="CommandProcessor.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace ProjectU.Game.Commands;

using ProjectU.Game.Services;
using ProjectU.Shared.Logging;
using Serilog;

/// <summary>
/// 命令处理器.
/// </summary>
public class CommandProcessor
{
    private readonly PlayerSession _session;

    public CommandProcessor(PlayerSession session)
    {
        this._session = session;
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

        Log.Information("Processing command: {Command} {Args}", cmd, args.Length > 0 ? string.Join(" ", args) : string.Empty);

        switch (cmd)
        {
            case "login":
                await this.HandleLogin(args);
                break;
            case "logout":
                await this.HandleLogout();
                break;
            case "addhp":
                await this.HandleAddHP(args);
                break;
            case "help":
                this.ShowHelp();
                break;
            case "status":
                this.ShowStatus();
                break;
            case "flush":
                await this.HandleFlush();
                break;
            default:
                Log.Warning("Unknown command: {Command}", cmd);
                Console.WriteLine($"Unknown command: {cmd}. Type 'help' for available commands.");
                break;
        }
    }

    private async Task HandleLogin(string[] args)
    {
        if (this._session.IsLoggedIn)
        {
            Log.Warning("Login attempt while already logged in");
            Console.WriteLine("You are already logged in. Logout first.");
            return;
        }

        if (args.Length == 0)
        {
            Log.Warning("Login command missing playerId argument");
            Console.WriteLine("Usage: login <playerId>");
            return;
        }

        var playerId = args[0];
        Console.WriteLine($"Logging in as {playerId}...");

        var success = await this._session.LoginAsync(playerId);
        if (success)
        {
            Log.Information("Player {PlayerId} logged in successfully", playerId);
            Console.WriteLine($"Logged in successfully! Welcome, {playerId}!");
        }
        else
        {
            Log.Error("Player {PlayerId} login failed", playerId);
        }
    }

    private async Task HandleLogout()
    {
        if (!this._session.IsLoggedIn)
        {
            Log.Warning("Logout attempt while not logged in");
            Console.WriteLine("You are not logged in.");
            return;
        }

        var playerId = this._session.PlayerId;
        await this._session.LogoutAsync();

        if (playerId != null)
        {
            Log.Information("Player {PlayerId} logged out", playerId);
        }

        Console.WriteLine("Logged out successfully.");
    }

    private async Task HandleAddHP(string[] args)
    {
        if (!this._session.IsLoggedIn)
        {
            Log.Warning("AddHP attempted while not logged in");
            Console.WriteLine("You must login first.");
            return;
        }

        if (args.Length == 0 || !int.TryParse(args[0], out var value))
        {
            Log.Warning("AddHP command missing or invalid value argument");
            Console.WriteLine("Usage: addhp <value>");
            return;
        }

        this._session.ModifyHP(value);
        Log.Information("HP modified by {Delta}: NewHP={NewHP}", value, this._session.LocalData.HP);
        Console.WriteLine($"HP {(value >= 0 ? "increased" : "decreased")} by {Math.Abs(value)}. Current HP: {this._session.LocalData.HP}");

        // 自动 flush
        await this._session.ManualFlushAsync();
    }

    private async Task HandleFlush()
    {
        if (!this._session.IsLoggedIn)
        {
            Log.Warning("Flush attempted while not logged in");
            Console.WriteLine("You must login first.");
            return;
        }

        Log.Information("Manual flush triggered");
        Console.WriteLine("Flushing data to server...");
        await this._session.ManualFlushAsync();
        Console.WriteLine("Flush completed.");
    }

    private void ShowStatus()
    {
        if (!this._session.IsLoggedIn)
        {
            Log.Warning("Status requested while not logged in");
            Console.WriteLine("You are not logged in.");
            return;
        }

        var data = this._session.LocalData;
        Console.WriteLine($"\n=== Player Status ===");
        Console.WriteLine($"Player ID: {data.PlayerId}");
        Console.WriteLine($"HP: {data.HP}/{data.MaxHP}");
        Console.WriteLine($"Level: {data.Level}");
        Console.WriteLine($"Experience: {data.Experience}");
        Console.WriteLine($"Status: {data.Status}");
        Console.WriteLine($"Token Expires: {this._session.Token?.ExpiresAt.ToLocalTime()}");
        Console.WriteLine("=====================\n");

        Log.Debug(
            "Status displayed for player {PlayerId}: HP={HP}, Status={Status}",
            data.PlayerId, data.HP, data.Status);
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
