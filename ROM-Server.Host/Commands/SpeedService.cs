using System.Collections.Concurrent;
using CandideServer.MessageModels.Entities;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using Shared.Entity;
using Shared.Entity.Components;

namespace ROMServer.Host.Commands;

/// <summary>通过 AccelerationScale 调整普通移动倍率 (基准 1920), 不修改 MovementSpeed stat 以避免冲刺异常.</summary>
internal static class SpeedService
{
    public const float DefaultMultiplier = 1f;
    public const float MinMultiplier = 1f;
    public const float MaxMultiplier = 10f;

    /// <summary>玩家默认 AccelerationScale, 与客户端 Globals.Game.Player 一致.</summary>
    public const float DefaultAccelerationScale = 1920f;

    private static readonly ConcurrentDictionary<int, float> Multipliers = new();
    private static readonly ConcurrentDictionary<int, float> LastSyncedScale = new();

    public static bool TryGetMultiplier(int playerId, out float multiplier)
        => Multipliers.TryGetValue(playerId, out multiplier);

    public static bool Set(ServerJoinedPlayerModel player, float multiplier)
    {
        if (MathF.Abs(multiplier - 1f) < 0.0001f)
        {
            Clear(player);
            return true;
        }

        if (multiplier < MinMultiplier || multiplier > MaxMultiplier)
            return false;

        Multipliers[player.Id] = multiplier;
        LastSyncedScale.TryRemove(player.Id, out _);
        return ApplyEffects(player, multiplier);
    }

    public static void Clear(ServerJoinedPlayerModel player)
    {
        Multipliers.TryRemove(player.Id, out _);
        LastSyncedScale.TryRemove(player.Id, out _);
        ResetAccelerationScale(player);
    }

    public static void Clear(int playerId)
    {
        if (PlayerLookup.TryFindById(playerId, out var player))
        {
            Clear(player);
            return;
        }

        Multipliers.TryRemove(playerId, out _);
        LastSyncedScale.TryRemove(playerId, out _);
    }

    public static void Revoke(ServerJoinedPlayerModel player) => Clear(player);

    public static void RevokeEffects(ServerJoinedPlayerModel player)
    {
        Multipliers.TryRemove(player.Id, out _);
        LastSyncedScale.TryRemove(player.Id, out _);
        ResetAccelerationScale(player);
    }

    public static void SustainAll()
    {
        foreach (var (playerId, multiplier) in Multipliers)
        {
            if (MathF.Abs(multiplier - 1f) < 0.0001f)
                continue;

            if (!PlayerLookup.TryFindById(playerId, out var player))
                continue;

            ApplyEffects(player, ClampMultiplier(multiplier));
        }
    }

    private static float ClampMultiplier(float multiplier)
        => Math.Clamp(multiplier, MinMultiplier, MaxMultiplier);

    private static bool ApplyEffects(ServerJoinedPlayerModel player, float multiplier)
    {
        if (player.EntityModel == null && !player.Dead)
            PlayerServerManager.SpawnPlayerEntity(player);

        var entity = player.Entity;
        if (entity == null)
        {
            Console.WriteLine(
                $"[ROM-Server] speed apply failed: player {player.Id} entity=null");
            return false;
        }

        var targetScale = DefaultAccelerationScale * multiplier;
        if (MathF.Abs(entity.AccelerationScale - targetScale) > 0.01f)
            entity.AccelerationScale = targetScale;

        SyncAccelerationScaleToClient(player, entity, force: false);
        return true;
    }

    private static void ResetAccelerationScale(ServerJoinedPlayerModel player)
    {
        if (player.Entity == null)
            return;

        player.Entity.AccelerationScale = DefaultAccelerationScale;
        LastSyncedScale.TryRemove(player.Id, out _);
        SyncAccelerationScaleToClient(player, player.Entity, force: true);
    }

    /// <summary>
    /// 玩家实体不走常规 entity-info 广播, 需单独推送给本人客户端以更新本地 AccelerationScale.
    /// </summary>
    private static void SyncAccelerationScaleToClient(
        ServerJoinedPlayerModel player,
        EntityWrapper entity,
        bool force)
    {
        var scale = entity.AccelerationScale;
        if (!force
            && LastSyncedScale.TryGetValue(player.Id, out var last)
            && MathF.Abs(last - scale) < 0.01f)
            return;

        LastSyncedScale[player.Id] = scale;

        var message = new EntityInfoMessage2
        {
            EntityId = entity.Id,
            Position = entity.Position,
            Direction = entity.Direction,
            Velocity = entity.Velocity,
            Acceleration = entity.Acceleration,
            AccelerationScale = scale,
            Health = entity.Health
        };

        if (entity.Mask.HasFlags(Component.Controller))
            message.ControllerState = entity.Controller.State;

        EntityServerService.SendEntitiesInformation(
            new List<EntityInfoMessage2> { message },
            new List<ImmovableEntityInfoMessage2>(),
            player.Peer);
    }
}
