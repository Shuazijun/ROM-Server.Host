using CandideServer.ServerManagers;
using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

internal static class HealHelper
{
    public static bool TryFullHeal(ServerJoinedPlayerModel player, out string? error)
    {
        error = null;
        var wasDead = player.Dead;

        if (wasDead)
        {
            player.Dead = false;
            if (player.Entity == null)
                PlayerServerManager.SpawnPlayerEntity(player);
        }

        var entity = player.Entity;
        if (entity == null)
        {
            error = "玩家实体未加载.";
            return false;
        }

        if (player.EntityModel != null)
            EntityServerManager.Heal(player.EntityModel, entity.MaxHealth);
        else
            entity.Heal(entity.MaxHealth);

        PlayerVitalitySync.SyncFullVitality(player, pushRevive: wasDead);
        return true;
    }
}
