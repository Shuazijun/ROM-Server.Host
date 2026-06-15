using CandideServer;
using CandideServer.MessageModels.Players;
using CandideServer.Server;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using HarmonyLib;
using ROMServer.Host.Commands;
using Shared.Entity;

namespace ROMServer.Host.Patches;

/// <summary>
/// 客户端通过 player-update 上报血量 (客户端权威).
/// 上帝模式/治疗需回推 change-player-health, 并在客户端误死亡时触发 respawn-player.
/// </summary>
[HarmonyPatch(typeof(PlayerServerService), nameof(PlayerServerService.PlayerUpdate))]
internal static class PlayerVitalityUpdatePatch
{
    [HarmonyPrefix]
    public static void Prefix(PlayerUpdateMessage message, ref float __state)
    {
        __state = message.Health;

        if (!PlayerServerService.JoinedPlayers.TryGetValue(message.PlayerId, out var player))
            return;

        if (!GodModeService.IsEnabled(player.Id))
            return;

        var max = PlayerVitalitySync.GetMaxHealth(player);
        if (message.Health < max)
            message.Health = max;
    }

    [HarmonyPostfix]
    public static void Postfix(PlayerUpdateMessage message, float __state)
    {
        if (!PlayerServerService.JoinedPlayers.TryGetValue(message.PlayerId, out var player))
            return;

        if (!GodModeService.IsEnabled(player.Id))
            return;

        var max = PlayerVitalitySync.GetMaxHealth(player);
        PlayerVitalitySync.ApplyServerVitality(player, max, PlayerVitalitySync.GetMaxEnergy(player));

        if (__state < max - 0.5f)
            PlayerVitalitySync.PushHealthToClient(player, max);

        GodModeService.UpdateAnchorFromPosition(player.Id, message.Position);

        if (player.Entity != null)
            GodModeService.TryCorrectKnockback(player, player.Entity);
    }
}

[HarmonyPatch(typeof(PlayerServerService), nameof(PlayerServerService.PlayerDied))]
internal static class PlayerVitalityDiedPatch
{
    [HarmonyPrefix]
    public static bool Prefix()
    {
        var player = ServerGlobals.CurrentPlayer;
        if (player == null || !GodModeService.IsEnabled(player.Id))
            return true;

        PlayerVitalitySync.ForceReviveFromGodMode(player);
        return false;
    }
}

[HarmonyPatch(typeof(PlayerServerManager), nameof(PlayerServerManager.PlayerEntityKilled))]
internal static class PlayerVitalityEntityKilledPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper entity)
    {
        if (!GodModeService.ShouldBlockDamage(entity))
            return true;

        if (PlayerServerManager.TryGetPlayerFromEntity(entity, out var player))
            PlayerVitalitySync.ForceReviveFromGodMode(player);

        return false;
    }
}

[HarmonyPatch(typeof(PlayerServerManager), nameof(PlayerServerManager.OnPlayerDied))]
internal static class PlayerVitalityOnDiedPatch
{
    [HarmonyPrefix]
    public static bool Prefix(ServerJoinedPlayerModel playerModel)
    {
        if (!GodModeService.ShouldBlockDeath(playerModel.Id))
            return true;

        PlayerVitalitySync.ForceReviveFromGodMode(playerModel);
        return false;
    }
}
