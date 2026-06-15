using CandideServer.EventBus;
using CandideServer.MessageModels.Players;
using CandideServer.Server;
using CandideServer.ServerServices;
using HarmonyLib;
using ROMServer.Host.Commands;
using ROMServer.Host.Util;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(PlayerServerService), nameof(PlayerServerService.Login))]
internal static class LoginSteamIdPatch
{
    [HarmonyPrefix]
    public static bool Prefix(LoginModelMessage loginMessage, EventBusArgs args)
    {
        var steamId = PlayerSteamRegistry.NormalizeSteamId(loginMessage.ExternalId)
                      ?? PlayerSteamResolver.FromPeer(args.Peer);
        var ip = PlayerIpResolver.FromPeer(args.Peer);
        var name = loginMessage.Name;

        if (!BanService.IsBanned(name, steamId, ip, out var reason))
            return true;

        Console.WriteLine($"[ROM-Server] Rejected banned login: {name} ({ip}) - {reason}");
        BaseServer.Instance.Kick(args.Peer);
        return false;
    }

    [HarmonyPostfix]
    public static void Postfix(LoginModelMessage loginMessage, EventBusArgs args)
    {
        var info = PlayerServerService.GetPlayerInfoFromPeerId(args.Peer.Id);
        if (!info.HasValue)
            return;

        var (_, joined) = info.Value;
        var steamId = PlayerSteamRegistry.NormalizeSteamId(loginMessage.ExternalId)
                      ?? PlayerSteamResolver.FromPeer(args.Peer);

        if (steamId != null)
        {
            PlayerSteamRegistry.Bind(joined.Id, args.Peer.Id, steamId);
            Console.WriteLine($"[ROM-Server] SteamID bound: {joined.CharacterModel.Character.Name} -> {steamId}");
        }

        MotdService.SendToPlayer(args, joined);
        ServerFileLog.NotifyAdminOnJoin(args.Peer, joined, steamId);
        AdminPrivilegeCleanup.OnJoin(joined);
    }
}

[HarmonyPatch(typeof(PlayerServerService), nameof(PlayerServerService.PeerDisconnect))]
internal static class DisconnectSteamIdPatch
{
    [HarmonyPostfix]
    public static void Postfix(CandideServer.Server.Network.ConnectedPeer peer)
    {
        PlayerSteamRegistry.UnbindPeer(peer.Id);
        var info = PlayerServerService.GetPlayerInfoFromPeerId(peer.Id);
        if (info.HasValue)
            AdminPrivilegeCleanup.OnDisconnect(info.Value.JoinedPlayer);
    }
}
