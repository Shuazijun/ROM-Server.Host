using CandideServer.MessageModels.PlayerCharacters;
using CandideServer.MessageModels.Players;
using CandideServer.Server;
using CandideServer.ServerManagers;
using CandideServer.ServerServices;
using Shared.Entity.Components;

namespace ROMServer.Host.Commands;

/// <summary>玩家生命/体力与服务端、客户端之间的同步.</summary>
internal static class PlayerVitalitySync
{
    public static float GetMaxHealth(ServerJoinedPlayerModel player)
    {
        var entity = player.Entity;
        if (entity != null && entity.Mask.HasFlags(Component.Health) && entity.MaxHealth > 0f)
            return entity.MaxHealth;

        if (player.CurrentHealth > 0f)
            return player.CurrentHealth;

        return 100f;
    }

    public static float GetMaxEnergy(ServerJoinedPlayerModel player)
    {
        var entity = player.Entity;
        if (entity != null && entity.Mask.HasFlags(Component.Stats))
            return entity.Stats.Get("Energy");

        if (player.CurrentEnergy > 0f)
            return player.CurrentEnergy;

        return 100f;
    }

    public static void ApplyServerVitality(ServerJoinedPlayerModel player, float health, float energy)
    {
        player.Dead = false;
        player.CurrentHealth = health;
        player.CurrentEnergy = energy;
        player.LastUpdateMessage.Health = health;

        if (player.EntityModel != null)
            player.EntityModel.Health = health;

        var entity = player.Entity;
        if (entity == null)
            return;

        if (entity.Mask.HasFlags(Component.Health))
        {
            ref var hc = ref entity.System.HealthComponent[entity.Eid];
            hc.Health = health;
            if (hc.MaxHealth > 0f && health > hc.MaxHealth)
                hc.Health = hc.MaxHealth;
        }

        if (entity.Mask.HasFlags(Component.Stats))
            entity.Energy = energy;
    }

    public static void PushHealthToClient(ServerJoinedPlayerModel player, float health)
    {
        PlayerServerService.SendChangePlayerHealth(player.Peer, health, setHealth: true);
    }

    public static void PushClientRevive(ServerJoinedPlayerModel player)
    {
        var character = player.CharacterModel.Character;
        BaseServer.Instance.SendHostMessage("respawn-player", new RespawnPlayerMessage
        {
            PlayerId = player.Id,
            WorldId = character.WorldId,
            Position = character.Position
        }, player.Peer);
    }

    public static void SyncFullVitality(ServerJoinedPlayerModel player, bool pushRevive = false)
    {
        if (player.Entity == null && !player.Dead)
            PlayerServerManager.SpawnPlayerEntity(player);

        var health = GetMaxHealth(player);
        var energy = GetMaxEnergy(player);
        ApplyServerVitality(player, health, energy);
        PushHealthToClient(player, health);

        if (pushRevive)
            PushClientRevive(player);
    }

    public static void ForceReviveFromGodMode(ServerJoinedPlayerModel player)
    {
        if (player.Entity == null)
            PlayerServerManager.SpawnPlayerEntity(player);

        SyncFullVitality(player, pushRevive: true);
    }
}
