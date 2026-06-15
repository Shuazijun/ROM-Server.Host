using System.Collections.Concurrent;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using Microsoft.Xna.Framework;
using Shared.Entity;
using Shared.Entity.Components;

namespace ROMServer.Host.Commands;

internal static class GodModeService
{
    private static readonly ConcurrentDictionary<int, bool> Enabled = new();
    private static readonly ConcurrentDictionary<int, byte> ForceKill = new();
    private static readonly ConcurrentDictionary<int, Vector3> AnchorPositions = new();

    public static bool IsEnabled(int playerId) => Enabled.TryGetValue(playerId, out var on) && on;

    public static bool Toggle(ServerJoinedPlayerModel player)
    {
        var next = !IsEnabled(player.Id);
        Set(player, next);
        return next;
    }

    public static void Set(ServerJoinedPlayerModel player, bool enabled)
    {
        if (enabled)
            Enabled[player.Id] = true;
        else
        {
            Enabled.TryRemove(player.Id, out _);
            AnchorPositions.TryRemove(player.Id, out _);
            GodModeClientEffects.Remove(player);
            if (player.Entity != null)
                player.Entity.Immovable = false;
        }

        if (enabled)
            SustainState(player);
        else
            PlayerVitalitySync.SyncFullVitality(player);
    }

    public static void Clear(int playerId)
    {
        if (PlayerLookup.TryFindById(playerId, out var player))
        {
            Revoke(player);
            return;
        }

        RevokeFlagsOnly(playerId);
    }

    public static void Revoke(ServerJoinedPlayerModel player)
    {
        if (IsEnabled(player.Id))
        {
            Set(player, false);
            return;
        }

        RevokeEffects(player);
    }

    public static void RevokeEffects(ServerJoinedPlayerModel player)
    {
        RevokeFlagsOnly(player.Id);
        GodModeClientEffects.Remove(player);

        var entity = player.Entity;
        if (entity == null)
            return;

        entity.Immovable = false;
        if (entity.Mask.HasFlags(Component.Health))
        {
            ref var health = ref entity.System.HealthComponent[entity.Eid];
            if (health.InvincibiltyTimer > 60f)
                health.InvincibiltyTimer = 0f;
        }
    }

    private static void RevokeFlagsOnly(int playerId)
    {
        Enabled.TryRemove(playerId, out _);
        ForceKill.TryRemove(playerId, out _);
        AnchorPositions.TryRemove(playerId, out _);
        GodModeClientEffects.Clear(playerId);
    }

    public static bool ShouldBlockDeath(int playerId)
        => IsEnabled(playerId) && !ForceKill.ContainsKey(playerId);

    public static bool ShouldBlockDamage(EntityWrapper? victim)
        => TryResolvePlayer(victim, out var player) && IsEnabled(player.Id);

    public static bool ShouldBlockKnockback(EntityWrapper? victim)
        => ShouldBlockDamage(victim);

    public static bool ShouldPreserveStats(EntityWrapper? entity)
        => TryResolvePlayer(entity, out var player) && IsEnabled(player.Id);

    public static void SustainAll()
    {
        foreach (var (playerId, on) in Enabled)
        {
            if (!on)
                continue;

            if (PlayerLookup.TryFindById(playerId, out var player))
                SustainState(player);
        }
    }

    public static void Kill(ServerJoinedPlayerModel player)
    {
        if (player.Dead)
            return;

        ForceKill[player.Id] = 1;
        try
        {
            PlayerServerManager.OnPlayerDied(player);
        }
        finally
        {
            ForceKill.TryRemove(player.Id, out _);
        }
    }

    public static void SustainState(ServerJoinedPlayerModel player)
    {
        if (!IsEnabled(player.Id))
            return;

        if (player.Entity == null && !player.Dead)
            PlayerServerManager.SpawnPlayerEntity(player);

        var entity = player.Entity;
        if (entity == null)
            return;

        GodModeClientEffects.EnsureApplied(player);

        if (entity.Mask.HasFlags(Component.Health))
        {
            ref var health = ref entity.System.HealthComponent[entity.Eid];
            if (health.MaxHealth > 0f)
                health.Health = health.MaxHealth;
            health.InvincibiltyTimer = float.MaxValue;
        }

        if (entity.Mask.HasFlags(Component.Stats))
        {
            var maxEnergy = entity.Stats.Get("Energy");
            if (entity.Energy < maxEnergy)
                entity.Energy = maxEnergy;
        }

        UpdateAnchorIfStable(player, entity);
    }

    public static void UpdateAnchorFromPosition(int playerId, Vector3 position)
    {
        if (!IsEnabled(playerId))
            return;

        AnchorPositions[playerId] = position;
    }

    public static bool TryCorrectKnockback(ServerJoinedPlayerModel player, EntityWrapper entity)
    {
        if (!IsEnabled(player.Id))
            return false;

        if (!HasActiveKnockback(entity))
            return false;

        ClearKnockbackState(entity);

        if (!AnchorPositions.TryGetValue(player.Id, out var anchor))
            anchor = player.CharacterModel.Character.Position;

        var worldId = player.CharacterModel.Character.WorldId;
        PlayerServerManager.MovePlayerCharacter(player, anchor, worldId, sendToPlayer: true);
        return true;
    }

    private static void UpdateAnchorIfStable(ServerJoinedPlayerModel player, EntityWrapper entity)
    {
        if (HasActiveKnockback(entity))
            return;

        AnchorPositions[player.Id] = player.CharacterModel.Character.Position;
    }

    private static bool HasActiveKnockback(EntityWrapper entity)
    {
        if (!entity.Mask.HasFlags(Component.Knockback))
            return false;

        // 仅击退状态计时器, 避免冲刺/高移速时误伤 Velocity
        return entity.KnockbackDuration > 0.15f;
    }

    private static void ClearKnockbackState(EntityWrapper entity)
    {
        if (entity.Mask.HasFlags(Component.Knockback))
        {
            entity.KnockbackVelocity = Vector3.Zero;
            entity.KnockbackDuration = 0f;
        }

        if (entity.StunDuration > 0f)
            entity.StunDuration = 0f;
    }

    private static bool TryResolvePlayer(EntityWrapper? entity, out ServerJoinedPlayerModel player)
    {
        player = null!;
        if (entity == null)
            return false;

        if (PlayerServerManager.TryGetPlayerFromEntity(entity, out var mapped))
        {
            player = mapped;
            return true;
        }

        foreach (var joined in PlayerServerService.JoinedPlayers.Values)
        {
            if (joined.Entity?.Id == entity.Id)
            {
                player = joined;
                return true;
            }
        }

        return false;
    }
}
