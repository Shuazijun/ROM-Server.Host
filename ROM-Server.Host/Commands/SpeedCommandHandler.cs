using System.Globalization;
using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

internal static class SpeedCommandHandler
{
    private const string GameUsageText = "speed [1-10] | speed <玩家|ID> [1-10]  (默认 1)";
    private const string ConsoleUsageText = "speed <玩家|ID> [1-10]  (默认 1)";

    public static bool TryHandleGame(CommandContext ctx, string command)
    {
        if (command != "speed")
            return false;

        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var parts = ctx.ArgParts;

        switch (parts.Length)
        {
            case 0:
                ApplyAndReply(ctx, ctx.Joined, SpeedService.DefaultMultiplier, notifyTarget: false);
                return true;

            case 1:
                if (TryParseMultiplier(parts[0], out var selfMultiplier, out _))
                {
                    ApplyAndReply(ctx, ctx.Joined, selfMultiplier, notifyTarget: false);
                    return true;
                }

                if (PlayerLookup.TryResolve(parts[0], out var target))
                {
                    ApplyAndReply(ctx, target, SpeedService.DefaultMultiplier, notifyTarget: target.Id != ctx.Joined.Id);
                    return true;
                }

                ctx.Reply($"无法识别参数 \"{parts[0]}\", 用法: .{GameUsageText}");
                return true;

            case 2:
                if (!PlayerLookup.TryResolve(parts[0], out target))
                {
                    ctx.Reply($"找不到玩家: {parts[0]}");
                    return true;
                }

                if (!TryParseMultiplier(parts[1], out var multiplier, out var parseError))
                {
                    ctx.Reply(parseError!);
                    return true;
                }

                ApplyAndReply(ctx, target, multiplier, notifyTarget: target.Id != ctx.Joined.Id);
                return true;

            default:
                GameUsage.Show(ctx, GameUsageText);
                return true;
        }
    }

    public static bool TryHandleConsole(string cmd)
    {
        var trimmed = cmd.Trim();
        if (!trimmed.Equals("speed", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("speed ", StringComparison.OrdinalIgnoreCase))
            return false;

        var parts = ConsoleCommandParser.ArgParts(trimmed.Length > 5 ? trimmed[5..] : "");

        switch (parts.Length)
        {
            case 0:
                ConsoleUsage.Show(ConsoleUsageText);
                Console.WriteLine("[ROM-Server] 控制台须指定玩家, 无法对\"自己\"操作.");
                return true;

            case 1:
                if (!PlayerLookup.TryResolve(parts[0], out var target))
                {
                    Console.WriteLine($"[ROM-Server] speed: 找不到玩家 {parts[0]}");
                    ConsoleUsage.Show(ConsoleUsageText);
                    return true;
                }

                ApplyConsole(target, SpeedService.DefaultMultiplier);
                return true;

            case 2:
                if (!PlayerLookup.TryResolve(parts[0], out target))
                {
                    Console.WriteLine($"[ROM-Server] speed: 找不到玩家 {parts[0]}");
                    return true;
                }

                if (!TryParseMultiplier(parts[1], out var multiplier, out var parseError))
                {
                    Console.WriteLine($"[ROM-Server] speed: {parseError}");
                    return true;
                }

                ApplyConsole(target, multiplier);
                return true;

            default:
                ConsoleUsage.Show(ConsoleUsageText);
                return true;
        }
    }

    private static void ApplyAndReply(
        CommandContext ctx,
        ServerJoinedPlayerModel target,
        float multiplier,
        bool notifyTarget)
    {
        if (!SpeedService.Set(target, multiplier))
        {
            ctx.Reply($"[Speed] 倍率须在 {SpeedService.MinMultiplier:g}–{SpeedService.MaxMultiplier:g} 之间.");
            return;
        }

        var name = target.CharacterModel.Character.Name;
        var label = FormatMultiplier(multiplier);

        if (target.Id == ctx.Joined.Id)
            ctx.Reply($"[Speed] 移动速度已设为 {label}.");
        else
            ctx.Reply($"[Speed] 已将 {name} 移动速度设为 {label}.");

        if (notifyTarget)
            ChatReply.ToPeer(target.Peer, $"[Speed] 管理员将你的移动速度设为 {label}.");

        Console.WriteLine(
            $"[ROM-Server] {ctx.Identity.Name} speed={label} -> {name} (player {target.Id})");
    }

    private static void ApplyConsole(ServerJoinedPlayerModel target, float multiplier)
    {
        if (!SpeedService.Set(target, multiplier))
        {
            Console.WriteLine(
                $"[ROM-Server] speed: 倍率须在 {SpeedService.MinMultiplier:g}–{SpeedService.MaxMultiplier:g} 之间.");
            return;
        }

        var label = FormatMultiplier(multiplier);
        Console.WriteLine(
            $"[ROM-Server] speed={label} -> {target.CharacterModel.Character.Name} (player {target.Id})");
    }

    private static bool TryParseMultiplier(string text, out float multiplier, out string? error)
    {
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out multiplier)
            && !float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out multiplier))
        {
            error = "倍率须为数字 (默认 1).";
            return false;
        }

        if (multiplier < SpeedService.MinMultiplier || multiplier > SpeedService.MaxMultiplier)
        {
            error = $"倍率须在 {SpeedService.MinMultiplier:g}–{SpeedService.MaxMultiplier:g} 之间.";
            return false;
        }

        error = null;
        return true;
    }

    private static string FormatMultiplier(float multiplier)
        => MathF.Abs(multiplier - 1f) < 0.0001f
            ? "1 (默认)"
            : multiplier.ToString("0.###", CultureInfo.InvariantCulture);
}
