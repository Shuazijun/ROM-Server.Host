using CandideServer.Server;
using HarmonyLib;
using ROMServer.Host.Commands;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(BaseServer), nameof(BaseServer.CheckCommand))]
internal static class ConsoleCommandPatch
{
    [HarmonyPrefix]
    public static bool Prefix(string text)
    {
        var cmd = text.Trim();
        if (cmd.Length == 0)
            return true;

        if (cmd.Equals("help", StringComparison.OrdinalIgnoreCase)
            || cmd.Equals("?", StringComparison.OrdinalIgnoreCase))
        {
            CommandHelp.PrintConsoleHelp();
            return false;
        }

        if (TryHandleSay(cmd))
            return false;

        if (BanCommandHandler.TryHandleConsole(cmd))
            return false;

        if (SpeedCommandHandler.TryHandleConsole(cmd))
            return false;

        if (RmReloadCommandHandler.TryHandleConsole(cmd))
            return false;

        if (AdminConsoleCommandHandler.TryHandle(cmd))
            return false;

        return true;
    }

    /// <returns>是否已处理 (true = 拦截原版命令).</returns>
    private static bool TryHandleSay(string cmd)
    {
        if (!cmd.Equals("say", StringComparison.OrdinalIgnoreCase)
            && !cmd.StartsWith("say ", StringComparison.OrdinalIgnoreCase))
            return false;

        var rest = cmd.Length > 3 ? cmd[3..] : "";
        if (rest.StartsWith(' '))
            rest = rest[1..];

        if (!SayHelper.TryBroadcast(rest, out var error))
        {
            Console.WriteLine($"[ROM-Server] say: {error}");
            Console.WriteLine("[ROM-Server] 用法: say <消息>  或  say \"含空格/换行的消息\"");
            return true;
        }

        Console.WriteLine("[ROM-Server] say -> all players");
        return true;
    }
}
