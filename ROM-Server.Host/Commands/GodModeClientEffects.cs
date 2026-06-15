using System.Collections.Concurrent;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using CandideServer.SyncStrategies;
using Shared.Aura.Args;
using Shared.Models.Stats;

namespace ROMServer.Host.Commands;

/// <summary>通过官方 aura 同步到客户端: 穿墙/碰撞免疫 + 击退抗性 + 体力回复.</summary>
internal static class GodModeClientEffects
{
    private const string CollisionImmunityAuraId = "aura:special:ignore_collisions";
    private const string KnockbackAuraId = "aura:consumable:resin_knockback_resist";
    private const string KnockbackInstanceId = "knockback_resist";
    private const string EnergyAuraId = "aura:consumable:energy_regen";
    private const string EnergyInstanceId = "energy_regen";

    private static readonly ConcurrentDictionary<int, Guid> AppliedEntityIds = new();

    public static void EnsureApplied(ServerJoinedPlayerModel player)
    {
        if (player.EntityModel == null)
            return;

        var entityId = player.EntityModel.Id;
        if (AppliedEntityIds.TryGetValue(player.Id, out var appliedId) && appliedId == entityId)
            return;

        if (player.Entity == null && !player.Dead)
            PlayerServerManager.SpawnPlayerEntity(player);

        AppliedEntityIds[player.Id] = entityId;
        var entity = player.EntityModel;
        var sync = SyncStrategy.Everyone();

        AuraServerManager.TryApplyAuraToEntity(
            CollisionImmunityAuraId,
            entity,
            ownerEntityId: null,
            overrideState: CreateCollisionImmunityArgs(),
            sync,
            skipResistanceCheck: true);

        AuraServerManager.TryApplyAuraToEntity(
            KnockbackAuraId,
            entity,
            ownerEntityId: null,
            overrideState: CreateKnockbackArgs(),
            sync,
            skipResistanceCheck: true);

        AuraServerManager.TryApplyAuraToEntity(
            EnergyAuraId,
            entity,
            ownerEntityId: null,
            overrideState: CreateEnergyArgs(),
            sync,
            skipResistanceCheck: true);
    }

    public static void Remove(ServerJoinedPlayerModel player)
    {
        AppliedEntityIds.TryRemove(player.Id, out _);

        if (player.EntityModel == null)
            return;

        var entity = player.EntityModel;
        var sync = SyncStrategy.Everyone();

        AuraServerManager.RemoveAuraFromEntity(
            CollisionImmunityAuraId,
            auraInstanceTypeId: null,
            entity,
            sync);

        AuraServerManager.RemoveAuraFromEntity(KnockbackAuraId, KnockbackInstanceId, entity, sync);
        AuraServerManager.RemoveAuraFromEntity(EnergyAuraId, EnergyInstanceId, entity, sync);
    }

    public static void Clear(int playerId) => AppliedEntityIds.TryRemove(playerId, out _);

    private static IgnoreCollisionsAuraArgs CreateCollisionImmunityArgs() => new()
    {
        AllowEntityCollisions = false,
        AllowTerrainCollisions = false
    };

    private static StatsChangeAuraArgs CreateKnockbackArgs() => new()
    {
        Duration = 86400f * 7f,
        StatsToAdd = new Dictionary<string, StatModificationData>
        {
            ["KnockbackResistance"] = new StatModificationData { Additive = 1f }
        }
    };

    private static StatsChangeAuraArgs CreateEnergyArgs() => new()
    {
        Duration = 86400f * 7f,
        StatsToAdd = new Dictionary<string, StatModificationData>
        {
            ["EnergyRegeneration"] = new StatModificationData { Additive = 500f },
            ["WeaponEnergyCost"] = new StatModificationData { Additive = -500f }
        }
    };
}
