using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

/// <summary>管理员临时特权: 断线撤销效果, 重连干净会话.</summary>
internal static class AdminPrivilegeCleanup
{
    public static void OnDisconnect(ServerJoinedPlayerModel joined)
    {
        var hadPrivileges = HadPrivilegedSessionState(joined.Id);
        RevokeAll(joined);
        if (hadPrivileges)
        {
            Console.WriteLine(
                $"[ROM-Server] Admin privileges revoked on disconnect: {joined.CharacterModel.Character.Name} (player {joined.Id})");
        }
    }

    public static void OnJoin(ServerJoinedPlayerModel joined)
    {
        RevokeAll(joined);
    }

    public static void OnEntityReady(ServerJoinedPlayerModel joined)
    {
        if (!GodModeService.IsEnabled(joined.Id))
            GodModeService.RevokeEffects(joined);

        if (!SpeedService.TryGetMultiplier(joined.Id, out _))
            SpeedService.RevokeEffects(joined);
    }

    private static bool HadPrivilegedSessionState(int playerId)
        => TempAuthService.IsAuthenticated(playerId)
           || GodModeService.IsEnabled(playerId)
           || SpeedService.TryGetMultiplier(playerId, out _);

    private static void RevokeAll(ServerJoinedPlayerModel joined)
    {
        TempAuthService.Revoke(joined.Id);
        GodModeService.Revoke(joined);
        SpeedService.Revoke(joined);
        TpaService.ClearForPlayer(joined.Id);
        TeleportCooldownService.Clear(joined.Id);
    }
}
