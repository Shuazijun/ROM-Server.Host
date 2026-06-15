namespace ROMServer.Host.Commands;

internal static class BanCommandHandler
{
    public static bool TryHandleGame(CommandContext ctx, string command)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        return command switch
        {
            "ban" => Execute("ban", ctx.Arg, ctx.Identity.Name, ctx.Reply, includeIp: false),
            "banall" => Execute("banall", ctx.Arg, ctx.Identity.Name, ctx.Reply, includeIp: true),
            "banip" => ExecuteBanIp(ctx.Arg, ctx.Identity.Name, ctx.Reply),
            "unban" => ExecuteUnban(ctx.Arg, ctx.Identity.Name, ctx.Reply),
            "unbanip" => ExecuteUnbanIp(ctx.Arg, ctx.Identity.Name, ctx.Reply),
            "banlist" => ExecuteBanlist(ctx.Reply),
            _ => false
        };
    }

    public static bool TryHandleConsole(string cmd)
    {
        var (command, args) = ConsoleCommandParser.Split(cmd);
        if (string.IsNullOrEmpty(command))
            return false;

        return command switch
        {
            "ban" => Execute("ban", args, "Console", Console.WriteLine, includeIp: false),
            "banall" => ExecuteBanAllConsole(args),
            "banip" => ExecuteBanIp(args, "Console", Console.WriteLine),
            "unban" => ExecuteUnban(args, "Console"),
            "unbanip" => ExecuteUnbanIp(args, "Console"),
            "banlist" => ExecuteBanlist(Console.WriteLine),
            _ => false
        };
    }

    private static bool ExecuteBanAllConsole(string? args)
    {
        var (target, reason) = SplitTargetAndReason(args);
        if (string.IsNullOrWhiteSpace(target))
        {
            ConsoleUsage.NeedPlayer("banall");
            return true;
        }

        if (!BanService.TryBanTarget(target, reason, "Console", includeIp: true, out var message))
        {
            Console.WriteLine($"[ROM-Server] [Ban] {message}");
            return true;
        }

        Console.WriteLine($"[ROM-Server] [Ban] {message}");
        Console.WriteLine($"[ROM-Server] Console banall {target}");
        return true;
    }

    private static bool Execute(string command, string? argString, string actor, Action<string> reply, bool includeIp)
    {
        var (target, reason) = SplitTargetAndReason(argString);
        if (string.IsNullOrWhiteSpace(target))
        {
            if (actor == "Console")
                ConsoleUsage.Show($"{command} <玩家|IP|SteamID> [原因]");
            else
                reply($"用法: .{command} <玩家|IP|SteamID> [原因]");
            return true;
        }

        if (!BanService.TryBanTarget(target, reason, actor, includeIp, out var message))
        {
            reply($"[Ban] {message}");
            return true;
        }

        reply($"[Ban] {message}");
        Console.WriteLine($"[ROM-Server] {actor} {command} {target}");
        return true;
    }

    private static bool ExecuteBanIp(string? argString, string actor, Action<string> reply)
    {
        var (target, reason) = SplitTargetAndReason(argString);
        if (string.IsNullOrWhiteSpace(target))
        {
            if (actor == "Console")
                ConsoleUsage.Show("banip <IP> [原因]");
            else
                reply("用法: .banip <IP> [原因]");
            return true;
        }

        if (!BanService.TryBanIp(target, reason, actor, out var message))
        {
            reply($"[Ban] {message}");
            return true;
        }

        reply($"[Ban] {message}");
        Console.WriteLine($"[ROM-Server] {actor} banip {target}");
        return true;
    }

    private static bool ExecuteUnban(string? argString, string actor, Action<string>? reply = null)
    {
        var target = argString?.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            if (actor == "Console")
                ConsoleUsage.Show("unban <玩家|IP|SteamID>");
            else
                reply!("用法: .unban <玩家|IP|SteamID>");
            return true;
        }

        if (!BanService.TryUnban(target, out var message))
        {
            Emit(actor, reply, $"[Ban] {message}");
            return true;
        }

        Emit(actor, reply, $"[Ban] {message}");
        Console.WriteLine($"[ROM-Server] {actor} unban {target}");
        return true;
    }

    private static bool ExecuteUnbanIp(string? argString, string actor, Action<string>? reply = null)
    {
        var target = argString?.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            if (actor == "Console")
                ConsoleUsage.Show("unbanip <IP>");
            else
                reply!("用法: .unbanip <IP>");
            return true;
        }

        if (!BanService.TryUnbanIp(target, out var message))
        {
            Emit(actor, reply, $"[Ban] {message}");
            return true;
        }

        Emit(actor, reply, $"[Ban] {message}");
        Console.WriteLine($"[ROM-Server] {actor} unbanip {target}");
        return true;
    }

    private static void Emit(string actor, Action<string>? reply, string message)
    {
        if (actor == "Console")
            Console.WriteLine($"[ROM-Server] {message}");
        else
            reply!(message);
    }

    private static bool ExecuteBanlist(Action<string> reply)
    {
        foreach (var line in BanService.FormatBanlist().Split('\n'))
            reply(line);
        return true;
    }

    private static (string? target, string? reason) SplitTargetAndReason(string? argString)
    {
        if (string.IsNullOrWhiteSpace(argString))
            return (null, null);

        var text = argString.Trim();
        var firstSpace = text.IndexOf(' ');
        if (firstSpace < 0)
            return (text, null);

        var target = text[..firstSpace];
        var reasonPart = text[(firstSpace + 1)..].Trim();
        if (reasonPart.StartsWith('"')
            && QuotedArgumentParser.TryParseMessage(reasonPart, out var quoted, out _))
            return (target, quoted);

        return (target, reasonPart);
    }
}
