using CandideServer.Server;
using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

/// <summary>控制台管理员指令: 须指定玩家 ID/名称 (控制台无\"自己\").</summary>
internal static class AdminConsoleCommandHandler
{
    private static readonly HashSet<string> GameOnlyCommands = new(StringComparer.OrdinalIgnoreCase)
    {
        "auth", "whoami", "me", "tpa", "tpahere", "tpaccept", "tpyes", "tpdeny", "tpno",
        "tpac", "tpacancel", "spawn", "setspawn", "item", "worldseed"
    };

    public static bool TryHandle(string cmd)
    {
        var (command, args) = ConsoleCommandParser.Split(cmd);
        if (string.IsNullOrEmpty(command))
            return false;

        if (GameOnlyCommands.Contains(command))
        {
            ConsoleUsage.GameOnly(command);
            return true;
        }

        return command switch
        {
            "god" => HandleGod(args),
            "kill" => HandleKill(args),
            "heal" => HandleHeal(args),
            "healall" => HandleHealAll(),
            "kick" => HandleKick(args),
            "tp" => HandleTp(args),
            "tphere" or "teleporthere" or "s" => HandleTpHere(args),
            "give" => HandleGive(args),
            "online" or "who" => HandleOnline(),
            _ => false
        };
    }

    private static bool HandleGod(string? args)
    {
        if (!TryRequirePlayer(args, "god", out var target))
            return true;

        var enabled = GodModeService.Toggle(target);
        Console.WriteLine($"[ROM-Server] god={(enabled ? "on" : "off")} -> {target.CharacterModel.Character.Name}");
        ChatReply.ToPeer(target.Peer, $"[God] 管理员将你的上帝模式设为 {(enabled ? "开启" : "关闭")}.");
        return true;
    }

    private static bool HandleKill(string? args)
    {
        if (!TryRequirePlayer(args, "kill", out var target))
            return true;

        if (target.Dead)
        {
            Console.WriteLine($"[ROM-Server] kill: {target.CharacterModel.Character.Name} 已死亡.");
            return true;
        }

        GodModeService.Kill(target);
        Console.WriteLine($"[ROM-Server] kill -> {target.CharacterModel.Character.Name}");
        return true;
    }

    private static bool HandleHeal(string? args)
    {
        if (!TryRequirePlayer(args, "heal", out var target))
            return true;

        if (!HealHelper.TryFullHeal(target, out var error))
        {
            Console.WriteLine($"[ROM-Server] heal: {error}");
            return true;
        }

        Console.WriteLine($"[ROM-Server] heal -> {target.CharacterModel.Character.Name}");
        ChatReply.ToPeer(target.Peer, "[Heal] 管理员已将你治疗至满状态.");
        return true;
    }

    private static bool HandleHealAll()
    {
        var count = 0;
        foreach (var player in PlayerServerService.JoinedPlayers.Values)
        {
            if (HealHelper.TryFullHeal(player, out _))
                count++;
        }

        Console.WriteLine($"[ROM-Server] healall -> {count} 名在线玩家");
        return true;
    }

    private static bool HandleKick(string? args)
    {
        if (string.IsNullOrWhiteSpace(args))
        {
            ConsoleUsage.Show("kick <玩家|ID>  或  kick <IP> (原版按 IP 踢出)");
            return true;
        }

        if (!PlayerLookup.TryResolve(args, out var target))
        {
            Console.WriteLine($"[ROM-Server] kick: 找不到玩家 {args}");
            ConsoleUsage.Show("kick <玩家|ID>  或  kick <IP> (原版按 IP 踢出)");
            return true;
        }

        BaseServer.Instance.Kick(target.Peer);
        Console.WriteLine($"[ROM-Server] kick -> {target.CharacterModel.Character.Name}");
        ChatReply.Broadcast($"{target.CharacterModel.Character.Name} 已被踢出.");
        return true;
    }

    private static bool HandleTp(string? args)
    {
        var parts = ConsoleCommandParser.ArgParts(args);
        if (parts.Length == 2)
        {
            if (!PlayerLookup.TryResolve(parts[0], out var subject))
            {
                Console.WriteLine($"[ROM-Server] tp: 找不到玩家 {parts[0]}");
                return true;
            }

            if (!PlayerLookup.TryResolve(parts[1], out var destination))
            {
                Console.WriteLine($"[ROM-Server] tp: 找不到玩家 {parts[1]}");
                return true;
            }

            TeleportHelper.MoveTo(subject, destination);
            Console.WriteLine($"[ROM-Server] tp {subject.CharacterModel.Character.Name} -> {destination.CharacterModel.Character.Name}");
            ChatReply.ToPeer(subject.Peer, $"[TP] 管理员将你传送到 {destination.CharacterModel.Character.Name}.");
            return true;
        }

        if (parts.Length != 2)
        {
            if (parts.Length == 1)
                ConsoleUsage.Missing("tp", "目标玩家", "tp <玩家A> <玩家B>");
            else
                ConsoleUsage.Show("tp <玩家A> <玩家B>");
            Console.WriteLine("[ROM-Server] 控制台须指定两名玩家.");
            return true;
        }

        return true;
    }

    private static bool HandleTpHere(string? args)
    {
        var parts = ConsoleCommandParser.ArgParts(args);
        if (parts.Length != 2)
        {
            if (parts.Length == 1)
                ConsoleUsage.Missing("tphere", "目标玩家", "tphere <被传送玩家> <目标玩家|ID>");
            else
                ConsoleUsage.Show("tphere <被传送玩家> <目标玩家|ID>");
            Console.WriteLine("[ROM-Server] 控制台须指定被传送者与目标玩家.");
            return true;
        }

        if (!PlayerLookup.TryResolve(parts[0], out var subject))
        {
            Console.WriteLine($"[ROM-Server] tphere: 找不到玩家 {parts[0]}");
            return true;
        }

        if (!PlayerLookup.TryResolve(parts[1], out var anchor))
        {
            Console.WriteLine($"[ROM-Server] tphere: 找不到玩家 {parts[1]}");
            return true;
        }

        TeleportHelper.MoveTo(subject, anchor);
        Console.WriteLine($"[ROM-Server] tphere {subject.CharacterModel.Character.Name} -> {anchor.CharacterModel.Character.Name}");
        ChatReply.ToPeer(subject.Peer, $"[TP] 管理员将你传送到 {anchor.CharacterModel.Character.Name} 身边.");
        return true;
    }
    private static bool HandleGive(string? args)
    {
        const string usage = "give <玩家|ID> <物品ID> [数量]";
        var parts = ConsoleCommandParser.ArgParts(args);
        if (parts.Length == 0)
        {
            ConsoleUsage.Show(usage);
            return true;
        }

        if (parts.Length == 1)
        {
            if (PlayerLookup.TryResolve(parts[0], out _))
                ConsoleUsage.Missing("give", "物品ID", usage);
            else
                ConsoleUsage.Show(usage);
            return true;
        }

        if (!PlayerLookup.TryResolve(parts[0], out var target))
        {
            Console.WriteLine($"[ROM-Server] give: 找不到玩家 {parts[0]}");
            return true;
        }

        if (!ItemGiveHelper.TryParseAmount(parts.Length > 2 ? parts[2] : null, out var amount, out var amountError))
        {
            Console.WriteLine($"[ROM-Server] give: {amountError}");
            return true;
        }

        var itemId = parts[1];
        if (!ItemGiveHelper.TryGive(target, itemId, amount, out var error))
        {
            Console.WriteLine($"[ROM-Server] give: {error}");
            return true;
        }

        Console.WriteLine($"[ROM-Server] give {itemId} x{amount} -> {target.CharacterModel.Character.Name}");
        ChatReply.ToPeer(target.Peer, $"[Give] 管理员给予你 {itemId} x{amount}.");
        return true;
    }

    private static bool HandleOnline()
    {
        var names = PlayerServerService.JoinedPlayers.Values
            .Select(p => $"{p.CharacterModel.Character.Name}({p.Id})")
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Console.WriteLine($"[ROM-Server] 在线 {names.Count}: {string.Join(", ", names)}");
        return true;
    }

    private static bool TryRequirePlayer(string? args, string command, out ServerJoinedPlayerModel target)
    {
        target = null!;
        if (string.IsNullOrWhiteSpace(args))
        {
            ConsoleUsage.NeedPlayer(command);
            return false;
        }

        if (!PlayerLookup.TryResolve(args, out target))
        {
            Console.WriteLine($"[ROM-Server] {command}: 找不到玩家 {args}");
            return false;
        }

        return true;
    }
}
