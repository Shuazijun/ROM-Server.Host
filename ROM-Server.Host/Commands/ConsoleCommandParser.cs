namespace ROMServer.Host.Commands;

internal static class ConsoleCommandParser
{
    public static (string Command, string? Args) Split(string cmd)
    {
        var trimmed = cmd.Trim();
        if (trimmed.Length == 0)
            return ("", null);

        if (trimmed.StartsWith('.'))
            trimmed = trimmed[1..];

        var space = trimmed.IndexOf(' ');
        if (space < 0)
            return (trimmed.ToLowerInvariant(), null);

        return (trimmed[..space].ToLowerInvariant(), trimmed[(space + 1)..].Trim());
    }

    public static string[] ArgParts(string? args)
        => string.IsNullOrWhiteSpace(args)
            ? Array.Empty<string>()
            : args.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

internal static class ConsoleUsage
{
    public static void NeedPlayer(string command)
    {
        Console.WriteLine($"[ROM-Server] 用法: {command} <玩家|ID>");
        Console.WriteLine("[ROM-Server] 控制台须指定玩家, 无法对\"自己\"操作.");
    }

    public static void Show(string usage) => Console.WriteLine($"[ROM-Server] 用法: {usage}");

    public static void Missing(string command, string param, string usage)
    {
        Console.WriteLine($"[ROM-Server] {command}: 缺少{param}.");
        Show(usage);
    }

    public static void GameOnly(string command) =>
        Console.WriteLine($"[ROM-Server] 指令 {command} 仅可在游戏内使用.");
}

internal static class GameUsage
{
    public static void Show(CommandContext ctx, string usage) => ctx.Reply($"用法: .{usage}");

    public static void Missing(CommandContext ctx, string param, string usage) =>
        ctx.Reply($"缺少{param}, 用法: .{usage}");
}
