using CandideServer.EventBus;
using CandideServer.MessageModels;
using CandideServer.Models.Player;
using CandideServer.ServerServices;
using ROMServer.Host.Commands;

namespace ROMServer.Host;

internal sealed class CommandContext
{
    public required PlayerChatLogCommandMessage Message { get; init; }
    public required EventBusArgs Args { get; init; }
    public required ServerPlayerCharacter Character { get; init; }
    public required ServerJoinedPlayerModel Joined { get; init; }
    public required PlayerIdentity Identity { get; init; }
    public PermissionLevel Level => PermissionService.GetLevel(Identity);

    public string Command => NormalizeCommand(Message.Command);

    private static string NormalizeCommand(string raw)
    {
        var s = raw.Trim();
        if (s.Length > 0 && s[0] == '.')
            s = s[1..];
        return s.Trim().ToLowerInvariant();
    }
    public string? Arg => string.IsNullOrWhiteSpace(Message.ArgumentString) ? null : Message.ArgumentString.Trim();

    public string[] ArgParts => string.IsNullOrWhiteSpace(Message.ArgumentString)
        ? Array.Empty<string>()
        : Message.ArgumentString.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public bool Has(PermissionLevel required) => Level >= required;

    /// <summary>管理权限校验(SteamID 永久权限或 .auth 临时权限)</summary>
    public bool HasStaff(PermissionLevel required)
    {
        if (!Has(required))
        {
            Deny();
            return false;
        }

        if (TempAuthService.IsAuthenticated(Identity.PlayerId))
            return true;

        if (!PermissionService.TryRequireSteam(Identity, out var msg))
        {
            Reply(msg!);
            return false;
        }

        return true;
    }

    public void Reply(string text) => ChatReply.ToPeer(Args.Peer, text);
    public void Deny() => Reply("你没有权限执行此指令.");
}

internal static class CommandRouter
{
    public static void Initialize()
    {
        Console.WriteLine("[ROM-Server] Commands: . prefix | help | say | ban | speed | rmreload | spawn tpa... | mod: online kick | admin: tp god ...");
    }

    public static bool TryHandle(PlayerChatLogCommandMessage msg, EventBusArgs args)
    {
        var playerInfo = PlayerServerService.GetPlayerInfoFromPeerId(args.Peer.Id);
        if (!playerInfo.HasValue)
            return false;

        var (character, joined) = playerInfo.Value;
        var ctx = new CommandContext
        {
            Message = msg,
            Args = args,
            Character = character,
            Joined = joined,
            Identity = PlayerResolver.FromJoined(character, joined, args)
        };

        var command = ctx.Command;
        if (string.IsNullOrEmpty(command))
            return false;

        if (GameCommands.TryExecute(ctx))
            return true;

        Console.WriteLine(
            $"[ROM-Server] Unknown command from {ctx.Identity.Name}: {command} {msg.ArgumentString}");

        ctx.Reply($"未知指令 {command}, 输入 .help 查看可用指令.");
        return true;
    }
}
