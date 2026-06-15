using CandideServer;
using CandideServer.Server;
using CandideServer.ServerServices;
using Microsoft.Xna.Framework;
using System.Globalization;

namespace ROMServer.Host.Commands;

/// <summary>游戏内聊天指令(前缀 .)</summary>
internal static class GameCommands
{
    public static bool TryExecute(CommandContext ctx)
    {
        return ctx.Command switch
        {
            "help" or "?" => Help(ctx),
            "whoami" or "me" => Whoami(ctx),
            "auth" => Auth(ctx),
            "worldseed" => WorldSeed(ctx),
            "online" or "list" or "who" => Online(ctx),
            "kick" => Kick(ctx),
            "tpa" => Tpa(ctx),
            "tpahere" => TpaHere(ctx),
            "tpaccept" or "tpyes" => TpAccept(ctx),
            "tpdeny" or "tpno" => TpDeny(ctx),
            "tpacancel" or "tpac" => TpaCancel(ctx),
            "spawn" => Spawn(ctx),
            "tp" => AdminTp(ctx),
            "tphere" or "teleporthere" => AdminTpHere(ctx),
            "god" => God(ctx),
            "kill" => Kill(ctx),
            "setspawn" => SetSpawn(ctx),
            "heal" => Heal(ctx),
            "healall" => HealAll(ctx),
            "give" => Give(ctx),
            "item" => SelfGive(ctx),
            "say" => Say(ctx),
            "ban" or "banall" or "banip" or "unban" or "unbanip" or "banlist"
                => BanCommandHandler.TryHandleGame(ctx, ctx.Command),
            "speed" => SpeedCommandHandler.TryHandleGame(ctx, ctx.Command),
            "rmreload" => RmReloadCommandHandler.TryHandleGame(ctx),
            _ => false
        };
    }

    private static bool Help(CommandContext ctx)
    {
        ctx.Reply(CommandHelp.BuildInGame(ctx.Level));
        return true;
    }

    private static bool WorldSeed(CommandContext ctx)
    {
        var seed = ServerGameState.Config.WorldSeed;
        ctx.Reply(seed.ToString(CultureInfo.InvariantCulture));
        return true;
    }

    private static bool Whoami(CommandContext ctx)
    {
        var role = PermissionNames.ToRoleName(ctx.Level);
        if (TempAuthService.IsAuthenticated(ctx.Identity.PlayerId))
            role += " (temp)";
        var steam = ctx.Identity.SteamId ?? "未识别";
        ctx.Reply($"[{role}] {ctx.Identity.Name} | SteamID: {steam}");
        return true;
    }

    private static bool Auth(CommandContext ctx)
    {
        if (TempAuthService.TryGetLevel(ctx.Identity.PlayerId, out var current))
        {
            ctx.Reply($"[Auth] 你已拥有临时 {PermissionNames.ToRoleName(current)} 权限.");
            return true;
        }

        var parts = ctx.ArgParts;
        string? roleArg;
        string phrase;

        if (parts.Length >= 2)
        {
            roleArg = parts[0];
            phrase = string.Join(' ', parts.Skip(1));
        }
        else if (parts.Length == 1)
        {
            roleArg = null;
            phrase = parts[0];
        }
        else
        {
            GameUsage.Show(ctx, "auth <角色> <密钥>  例: .auth mod <key>");
            return true;
        }

        if (!PermissionService.TryAuthenticate(ctx.Identity.PlayerId, roleArg, phrase, out var granted, out var error))
        {
            ctx.Reply(error!);
            return true;
        }

        var roleName = PermissionNames.ToRoleName(granted);
        ctx.Reply($"[Auth] 认证成功, 临时 {roleName} 权限已生效, 断线后失效.");
        Console.WriteLine($"[ROM-Server] Temp auth: {ctx.Identity.Name} (player {ctx.Identity.PlayerId}) -> {roleName}");
        return true;
    }

    private static bool Online(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Moderator))
            return true;

        var names = PlayerServerService.JoinedPlayers.Values
            .Select(p => p.CharacterModel.Character.Name)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToList();

        ctx.Reply($"在线 {names.Count}/{PlayerServerService.JoinedPlayers.Count}: {string.Join(", ", names)}");
        return true;
    }

    private static bool Kick(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Moderator))
            return true;

        var targetName = ctx.Arg;
        if (string.IsNullOrEmpty(targetName))
        {
            GameUsage.Show(ctx, "kick <玩家>");
            return true;
        }

        if (!PlayerLookup.TryFind(targetName, out var target))
        {
            ctx.Reply($"找不到玩家: {targetName}");
            return true;
        }

        BaseServer.Instance.Kick(target.Peer);
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} kicked {target.CharacterModel.Character.Name}");
        ChatReply.Broadcast($"{target.CharacterModel.Character.Name} 已被踢出.");
        return true;
    }

    private static bool Tpa(CommandContext ctx)
    {
        var targetName = ctx.Arg;
        if (string.IsNullOrEmpty(targetName))
        {
            GameUsage.Show(ctx, "tpa <玩家>");
            return true;
        }

        if (!PlayerLookup.TryFind(targetName, out var target))
        {
            ctx.Reply($"找不到玩家: {targetName}");
            return true;
        }

        if (!TpaService.TryCreateRequest(ctx.Joined, target, TpaRequestType.RequesterToTarget, out var error))
        {
            ctx.Reply(error!);
            return true;
        }

        ctx.Reply($"已向 {target.CharacterModel.Character.Name} 发送传送请求({PlayerCommandConfig.TpaRequestTimeout.TotalSeconds:0}s 内有效).");
        ChatReply.ToPeer(target.Peer,
            $"[TPA] {ctx.Identity.Name} 请求传送到你这里 -> .tpaccept / .tpdeny");
        return true;
    }

    private static bool TpaHere(CommandContext ctx)
    {
        var targetName = ctx.Arg;
        if (string.IsNullOrEmpty(targetName))
        {
            GameUsage.Show(ctx, "tpahere <玩家>");
            return true;
        }

        if (!PlayerLookup.TryFind(targetName, out var target))
        {
            ctx.Reply($"找不到玩家: {targetName}");
            return true;
        }

        if (!TpaService.TryCreateRequest(ctx.Joined, target, TpaRequestType.TargetToRequester, out var error))
        {
            ctx.Reply(error!);
            return true;
        }

        ctx.Reply($"已邀请 {target.CharacterModel.Character.Name} 传送到你身边({PlayerCommandConfig.TpaRequestTimeout.TotalSeconds:0}s 内有效).");
        ChatReply.ToPeer(target.Peer,
            $"[TPA] {ctx.Identity.Name} 邀请你传送到他身边 -> .tpaccept / .tpdeny");
        return true;
    }

    private static bool TpAccept(CommandContext ctx)
    {
        TpaRequest? request;

        if (ctx.ArgParts.Length == 0)
        {
            if (!TpaService.TryGetIncoming(ctx.Joined.Id, out request) || request == null)
            {
                ctx.Reply("你没有待处理的传送请求.");
                return true;
            }
        }
        else
        {
            if (!TpaService.TryGetIncomingFrom(ctx.Joined.Id, ctx.ArgParts[0], out request) || request == null)
            {
                ctx.Reply($"没有来自 {ctx.ArgParts[0]} 的传送请求.");
                return true;
            }
        }

        if (!ExecuteTpa(request, out var error))
        {
            ctx.Reply(error ?? "传送失败:对方已离线或请求已过期.");
            if (error == null)
                TpaService.TryRemove(request);
            return true;
        }

        TpaService.TryRemove(request);
        return true;
    }

    private static bool TpDeny(CommandContext ctx)
    {
        TpaRequest? request;

        if (ctx.ArgParts.Length == 0)
        {
            if (!TpaService.TryGetIncoming(ctx.Joined.Id, out request) || request == null)
            {
                ctx.Reply("你没有待处理的传送请求.");
                return true;
            }
        }
        else
        {
            if (!TpaService.TryGetIncomingFrom(ctx.Joined.Id, ctx.ArgParts[0], out request) || request == null)
            {
                ctx.Reply($"没有来自 {ctx.ArgParts[0]} 的传送请求.");
                return true;
            }
        }

        TpaService.TryRemove(request);
        ctx.Reply($"已拒绝 {request.RequesterName} 的传送请求.");

        if (PlayerLookup.TryFindById(request.RequesterId, out var requester))
            ChatReply.ToPeer(requester.Peer, $"[TPA] {ctx.Identity.Name} 拒绝了你的传送请求.");

        return true;
    }

    private static bool TpaCancel(CommandContext ctx)
    {
        if (!TpaService.TryCancelOutgoing(ctx.Joined.Id, out var request) || request == null)
        {
            ctx.Reply("你没有进行中的出站传送请求.");
            return true;
        }

        ctx.Reply($"已取消对 {request.TargetName} 的传送请求.");

        if (PlayerLookup.TryFindById(request.TargetId, out var target))
            ChatReply.ToPeer(target.Peer, $"[TPA] {ctx.Identity.Name} 取消了传送请求.");

        return true;
    }

    private static bool ExecuteTpa(TpaRequest request, out string? acceptorError)
    {
        acceptorError = null;

        if (!PlayerLookup.TryFindById(request.RequesterId, out var requester)
            || !PlayerLookup.TryFindById(request.TargetId, out var target))
            return false;

        var traveler = request.Type switch
        {
            TpaRequestType.RequesterToTarget => requester,
            TpaRequestType.TargetToRequester => target,
            _ => null
        };

        if (traveler == null)
            return false;

        if (!TeleportCooldownService.TryCheck(traveler.Id, out var remaining))
        {
            acceptorError = $"传送失败: {traveler.CharacterModel.Character.Name} 仍有 {remaining}s 冷却.";
            ChatReply.ToPeer(traveler.Peer, $"[TPA] 传送冷却中, 请 {remaining}s 后再试.");
            return false;
        }

        switch (request.Type)
        {
            case TpaRequestType.RequesterToTarget:
                TeleportHelper.MoveTo(requester, target);
                TeleportCooldownService.Record(requester.Id);
                ChatReply.ToPeer(requester.Peer, $"[TPA] 已传送到 {target.CharacterModel.Character.Name}.");
                ChatReply.ToPeer(target.Peer, $"[TPA] 已同意 {requester.CharacterModel.Character.Name} 的传送请求.");
                break;

            case TpaRequestType.TargetToRequester:
                TeleportHelper.MoveTo(target, requester);
                TeleportCooldownService.Record(target.Id);
                ChatReply.ToPeer(target.Peer, $"[TPA] 已传送到 {requester.CharacterModel.Character.Name}.");
                ChatReply.ToPeer(requester.Peer, $"[TPA] {target.CharacterModel.Character.Name} 已传送到你身边.");
                break;
        }

        Console.WriteLine($"[ROM-Server] TPA accepted: {request.RequesterName} <-> {request.TargetName} ({request.Type})");
        return true;
    }

    private static bool Spawn(CommandContext ctx)
    {
        if (!PlayerCommandConfig.TryGetSpawnPoint(out var position, out var worldId))
        {
            ctx.Reply("出生点尚未设置, 请联系管理员使用 .setspawn.");
            return true;
        }

        if (!TeleportCooldownService.TryCheck(ctx.Joined.Id, out var remaining))
        {
            ctx.Reply($"传送冷却中, 请 {remaining}s 后再试.");
            return true;
        }

        TeleportHelper.MoveTo(ctx.Joined, position, worldId);
        TeleportCooldownService.Record(ctx.Joined.Id);
        ctx.Reply("[Spawn] 已传送到出生点.");
        Console.WriteLine($"[ROM-Server] Spawn: {ctx.Identity.Name}");
        return true;
    }

    private static bool SetSpawn(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var character = ctx.Joined.CharacterModel.Character;
        var position = character.Position;
        var worldId = character.WorldId;

        PlayerCommandConfig.TrySetSpawn(position, worldId);
        ctx.Reply($"[Spawn] 出生点已设为当前位置 ({position.X:F1}, {position.Y:F1}, {position.Z:F1}).");
        Console.WriteLine($"[ROM-Server] SetSpawn: {ctx.Identity.Name} -> {worldId} ({position.X:F1}, {position.Y:F1}, {position.Z:F1})");
        return true;
    }

    private static bool AdminTp(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var parts = ctx.ArgParts;
        if (parts.Length == 1)
        {
            if (!PlayerLookup.TryFind(parts[0], out var target))
            {
                ctx.Reply($"找不到玩家: {parts[0]}");
                return true;
            }

            TeleportHelper.MoveTo(ctx.Joined, target);
            ctx.Reply($"[TP] 已传送到 {target.CharacterModel.Character.Name}.");
            return true;
        }

        if (parts.Length == 2)
        {
            if (!PlayerLookup.TryFind(parts[0], out var subject))
            {
                ctx.Reply($"找不到玩家: {parts[0]}");
                return true;
            }

            if (!PlayerLookup.TryFind(parts[1], out var destination))
            {
                ctx.Reply($"找不到玩家: {parts[1]}");
                return true;
            }

            TeleportHelper.MoveTo(subject, destination);
            ctx.Reply($"[TP] 已将 {subject.CharacterModel.Character.Name} 传到 {destination.CharacterModel.Character.Name}.");
            ChatReply.ToPeer(subject.Peer, $"[TP] 管理员将你传送到 {destination.CharacterModel.Character.Name}.");
            return true;
        }

        GameUsage.Show(ctx, "tp <玩家> | tp <玩家A> <玩家B>");
        return true;
    }

    private static bool AdminTpHere(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var arg = ctx.Arg;
        if (string.IsNullOrEmpty(arg))
        {
            GameUsage.Show(ctx, "tphere <玩家|@all>");
            return true;
        }

        if (string.Equals(arg, "@all", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var player in PlayerServerService.JoinedPlayers.Values)
            {
                if (player.Id == ctx.Joined.Id)
                    continue;
                TeleportHelper.MoveTo(player, ctx.Joined);
            }

            ctx.Reply("[TP] 已将所有玩家传送到你身边.");
            return true;
        }

        if (!PlayerLookup.TryFind(arg, out var target))
        {
            ctx.Reply($"找不到玩家: {arg}");
            return true;
        }

        TeleportHelper.MoveTo(target, ctx.Joined);
        ctx.Reply($"[TP] 已将 {target.CharacterModel.Character.Name} 传送到你身边.");
        ChatReply.ToPeer(target.Peer, $"[TP] 管理员将你传送到 {ctx.Identity.Name} 身边.");
        return true;
    }

    private static bool God(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        if (string.IsNullOrEmpty(ctx.Arg))
        {
            var enabled = GodModeService.Toggle(ctx.Joined);
            ctx.Reply($"[God] 上帝模式 {(enabled ? "开启" : "关闭")}.");
            Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} god={(enabled ? "on" : "off")} (self)");
            return true;
        }

        if (!PlayerLookup.TryFind(ctx.Arg, out var target))
        {
            ctx.Reply($"找不到玩家: {ctx.Arg}");
            return true;
        }

        var targetEnabled = GodModeService.Toggle(target);
        ctx.Reply($"[God] 已将 {target.CharacterModel.Character.Name} 上帝模式设为 {(targetEnabled ? "开启" : "关闭")}.");
        ChatReply.ToPeer(target.Peer, $"[God] 管理员将你的上帝模式设为 {(targetEnabled ? "开启" : "关闭")}.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} god={(targetEnabled ? "on" : "off")} -> {target.CharacterModel.Character.Name}");
        return true;
    }

    private static bool Kill(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        if (string.IsNullOrEmpty(ctx.Arg))
        {
            if (ctx.Joined.Dead)
            {
                ctx.Reply("[Kill] 你已经死亡.");
                return true;
            }

            GodModeService.Kill(ctx.Joined);
            ctx.Reply("[Kill] 已击杀自己.");
            Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} killed self");
            return true;
        }

        if (!PlayerLookup.TryFind(ctx.Arg, out var target))
        {
            ctx.Reply($"找不到玩家: {ctx.Arg}");
            return true;
        }

        if (target.Dead)
        {
            ctx.Reply($"[Kill] {target.CharacterModel.Character.Name} 已经死亡.");
            return true;
        }

        GodModeService.Kill(target);
        ctx.Reply($"[Kill] 已击杀 {target.CharacterModel.Character.Name}.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} killed {target.CharacterModel.Character.Name}");
        return true;
    }

    private static bool Heal(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        ServerJoinedPlayerModel target;
        if (string.IsNullOrEmpty(ctx.Arg))
        {
            target = ctx.Joined;
        }
        else if (!PlayerLookup.TryResolve(ctx.Arg, out target))
        {
            ctx.Reply($"找不到玩家: {ctx.Arg}");
            return true;
        }

        if (!HealHelper.TryFullHeal(target, out var error))
        {
            ctx.Reply($"[Heal] {error}");
            return true;
        }

        var name = target.CharacterModel.Character.Name;
        if (target.Id == ctx.Joined.Id)
            ctx.Reply("[Heal] 已恢复满血满体力.");
        else
        {
            ctx.Reply($"[Heal] 已治疗 {name}.");
            ChatReply.ToPeer(target.Peer, "[Heal] 管理员已将你恢复满血满体力.");
        }

        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} healed {name}");
        return true;
    }

    private static bool HealAll(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var healed = 0;
        foreach (var player in PlayerServerService.JoinedPlayers.Values)
        {
            if (HealHelper.TryFullHeal(player, out _))
                healed++;
        }

        ctx.Reply($"[Heal] 已治疗 {healed}/{PlayerServerService.JoinedPlayers.Count} 名在线玩家.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} healall ({healed})");
        return true;
    }

    private static bool Give(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        const string usage = "give <玩家|ID> <物品ID> [数量]";
        var parts = ctx.ArgParts;
        if (parts.Length == 0)
        {
            GameUsage.Show(ctx, usage);
            return true;
        }

        if (parts.Length == 1)
        {
            if (PlayerLookup.TryResolve(parts[0], out _))
                GameUsage.Missing(ctx, "物品ID", usage);
            else
                GameUsage.Show(ctx, usage);
            return true;
        }

        if (!PlayerLookup.TryResolve(parts[0], out var target))
        {
            ctx.Reply($"找不到玩家: {parts[0]}");
            return true;
        }

        var itemId = parts[1];
        if (!ItemGiveHelper.TryParseAmount(parts.Length > 2 ? parts[2] : null, out var amount, out var amountError))
        {
            ctx.Reply(amountError!);
            return true;
        }

        if (!ItemGiveHelper.TryGive(target, itemId, amount, out var error))
        {
            ctx.Reply($"[Give] {error}");
            return true;
        }

        var targetName = target.CharacterModel.Character.Name;
        ctx.Reply($"[Give] 已给予 {targetName} {itemId} x{amount}.");
        ChatReply.ToPeer(target.Peer, $"[Give] 管理员给予你 {itemId} x{amount}.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} give {targetName} {itemId} x{amount}");
        return true;
    }

    private static bool SelfGive(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        var parts = ctx.ArgParts;
        if (parts.Length < 1)
        {
            GameUsage.Show(ctx, "item <物品ID> [数量]");
            return true;
        }

        var itemId = parts[0];
        if (!ItemGiveHelper.TryParseAmount(parts.Length > 1 ? parts[1] : null, out var amount, out var amountError))
        {
            ctx.Reply(amountError!);
            return true;
        }

        if (!ItemGiveHelper.TryGive(ctx.Joined, itemId, amount, out var error))
        {
            ctx.Reply($"[Give] {error}");
            return true;
        }

        ctx.Reply($"[Give] 已获得 {itemId} x{amount}.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} self-give {itemId} x{amount}");
        return true;
    }

    private static bool Say(CommandContext ctx)
    {
        if (!ctx.HasStaff(PermissionLevel.Admin))
            return true;

        if (!SayHelper.TryBroadcast(ctx.Arg, out var error))
        {
            ctx.Reply($"[Say] {error}");
            GameUsage.Show(ctx, "say <消息>  或  .say \"含空格/换行的消息\"");
            return true;
        }

        ctx.Reply("[Say] 公告已发送.");
        Console.WriteLine($"[ROM-Server] {ctx.Identity.Name} say -> all players");
        return true;
    }
}
