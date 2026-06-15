namespace ROMServer.Host.Commands;

internal static class RmReloadCommandHandler
{
    public static bool TryHandleGame(CommandContext ctx)
    {
        if (ctx.Command != "rmreload")
            return false;

        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        ApplyAndReply(ctx);
        return true;
    }

    public static bool TryHandleConsole(string cmd)
    {
        if (!cmd.Trim().Equals("rmreload", StringComparison.OrdinalIgnoreCase))
            return false;

        ApplyToConsole();
        return true;
    }

    private static void ApplyAndReply(CommandContext ctx)
    {
        var lines = ConfigReloadService.ReloadAll();
        ctx.Reply("[Reload] 配置已重载:\n" + string.Join("\n", lines));
        LogToConsole(ctx.Identity.Name, lines);
    }

    private static void ApplyToConsole()
    {
        var lines = ConfigReloadService.ReloadAll();
        LogToConsole("console", lines);
    }

    private static void LogToConsole(string who, IReadOnlyList<string> lines)
    {
        Console.WriteLine($"[ROM-Server] {who} rmreload:");
        foreach (var line in lines)
            Console.WriteLine($"[ROM-Server]   {line}");
    }
}
