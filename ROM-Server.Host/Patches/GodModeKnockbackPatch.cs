using CandideServer;
using CandideServer.MessageModels;
using CandideServer.Server;
using CandideServer.ServerServices;
using HarmonyLib;
using ROMServer.Host.Commands;
using Shared.Combat;
using Shared.Entity;
using Microsoft.Xna.Framework;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.ApplyKnockback), typeof(EntityWrapper), typeof(Vector3), typeof(float), typeof(float))]
internal static class GodModeApplyKnockbackPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper victim)
        => !GodModeService.ShouldBlockKnockback(victim);
}

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.ApplyKnockback), typeof(EntityWrapper), typeof(HitInfo))]
internal static class GodModeApplyKnockbackHitInfoPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper victim)
        => !GodModeService.ShouldBlockKnockback(victim);
}

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.ApplyKnockbackWithoutResist), typeof(EntityWrapper), typeof(float), typeof(Vector2))]
internal static class GodModeApplyKnockbackNoResistPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper victim)
        => !GodModeService.ShouldBlockKnockback(victim);
}

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.ApplyKnockbackWithoutResist), typeof(EntityWrapper), typeof(float), typeof(float), typeof(Vector2))]
internal static class GodModeApplyKnockbackNoResistDurationPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper victim)
        => !GodModeService.ShouldBlockKnockback(victim);
}

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.SetKnockback))]
internal static class GodModeSetKnockbackPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper entity)
        => !GodModeService.ShouldBlockKnockback(entity);
}

[HarmonyPatch(typeof(SharedCombatHandler), nameof(SharedCombatHandler.CalculateAndApplyKnockback))]
internal static class GodModeCalculateKnockbackPatch
{
    [HarmonyPrefix]
    public static bool Prefix(EntityWrapper victim)
        => !GodModeService.ShouldBlockKnockback(victim);
}

[HarmonyPatch(typeof(EntityServerService), nameof(EntityServerService.Send_DealDamage))]
internal static class GodModeDealDamageBroadcastPatch
{
    [HarmonyPrefix]
    public static void Prefix(DealDamageMessage message)
    {
        if (!ServerGameState.Entities.TryGetValue(message.VictimId, out var model))
            return;

        if (!GodModeService.ShouldBlockDamage(model.EntityWrapper))
            return;

        message.Damage = 0f;
        message.ShowDamageText = false;

        var hitInfo = message.HitInfo;
        hitInfo.Knockback = 0f;
        hitInfo.StunPower = 0f;
        hitInfo.ResistedKnockbackPercentage = 1f;
        message.HitInfo = hitInfo;
    }
}
