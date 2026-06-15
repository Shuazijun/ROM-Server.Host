using System.Collections.Concurrent;
using ROMServer.Host.Util;

namespace ROMServer.Host.Commands;

/// <summary>.spawn / TPA 成功传送后的玩家冷却.</summary>
internal static class TeleportCooldownService
{
    private static readonly ConcurrentDictionary<int, DateTime> LastTeleportByPlayer = new();

    public static bool TryCheck(int playerId, out int remainingSeconds)
    {
        remainingSeconds = 0;
        var cooldown = PlayerCommandConfig.TeleportCooldownSeconds;
        if (cooldown <= 0)
            return true;

        if (!LastTeleportByPlayer.TryGetValue(playerId, out var last))
            return true;

        var elapsed = (LocalTime.Now - last).TotalSeconds;
        if (elapsed >= cooldown)
            return true;

        remainingSeconds = (int)Math.Ceiling(cooldown - elapsed);
        return false;
    }

    public static void Record(int playerId) =>
        LastTeleportByPlayer[playerId] = LocalTime.Now;

    public static void Clear(int playerId) =>
        LastTeleportByPlayer.TryRemove(playerId, out _);
}
