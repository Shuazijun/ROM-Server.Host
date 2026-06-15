using CandideServer.Server;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using CandideServer.ServerSystems;
using HarmonyLib;
using ROMServer.Host.Commands;
using Shared.Combat;
using Shared.Entity;
using Shared.Entity.Components;

namespace ROMServer.Host.Patches;

/// <summary>拦截所有伤害入口 (含绕过 EntityServerManager 的路径).</summary>
[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.DoDamage))]
internal static class GodModeDoDamagePatch
{
    [HarmonyPrefix]
    public static bool Prefix(DamageInfo damageInfo, ref float __result)
    {
        if (!GodModeService.ShouldBlockDamage(damageInfo.Victim))
            return true;

        __result = 0f;
        return false;
    }
}

[HarmonyPatch(typeof(EntityServerManager), nameof(EntityServerManager.ApplyDamage))]
internal static class GodModeEntityDamagePatch
{
    [HarmonyPrefix]
    public static bool Prefix(DamageInfo damageInfo, bool fromNetwork)
    {
        if (GodModeService.ShouldBlockDamage(damageInfo.Victim))
            return false;

        return true;
    }
}

[HarmonyPatch(typeof(EntityWrapper), nameof(EntityWrapper.Health), MethodType.Setter)]
internal static class GodModeHealthSetterPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityWrapper __instance, ref float value)
    {
        if (!GodModeService.ShouldPreserveStats(__instance))
            return;

        var max = __instance.MaxHealth;
        if (max > 0f && value < max)
            value = max;
    }
}

[HarmonyPatch(typeof(EntityWrapper), nameof(EntityWrapper.Energy), MethodType.Setter)]
internal static class GodModeEnergySetterPatch
{
    [HarmonyPrefix]
    public static void Prefix(EntityWrapper __instance, ref float value)
    {
        if (!GodModeService.ShouldPreserveStats(__instance))
            return;

        if (!__instance.Mask.HasFlags(Component.Stats))
            return;

        var max = __instance.Stats.Get("Energy");
        if (value < max)
            value = max;
    }
}

[HarmonyPatch(typeof(PlayerServerSystem), nameof(PlayerServerSystem.Update))]
internal static class ServerTickPatch
{
    [HarmonyPostfix]
    public static void Postfix()
    {
        GodModeService.SustainAll();
        SpeedService.SustainAll();
        BroadcastService.Tick();
    }
}
