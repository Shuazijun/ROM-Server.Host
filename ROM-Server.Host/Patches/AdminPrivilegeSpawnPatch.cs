using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using HarmonyLib;
using ROMServer.Host.Commands;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(PlayerServerManager), nameof(PlayerServerManager.SpawnPlayerEntity))]
internal static class AdminPrivilegeSpawnPatch
{
    [HarmonyPostfix]
    public static void Postfix(ServerJoinedPlayerModel playerModel)
        => AdminPrivilegeCleanup.OnEntityReady(playerModel);
}
