using System.Collections.Concurrent;

namespace ROMServer.Host;

/// <summary>玩家 SteamID 绑定(peer / playerId -> steamId)</summary>
internal static class PlayerSteamRegistry
{
    private static readonly ConcurrentDictionary<int, string> ByPlayerId = new();
    private static readonly ConcurrentDictionary<int, string> ByPeerId = new();

    public static void Bind(int playerId, int peerId, string steamId)
    {
        var normalized = NormalizeSteamId(steamId);
        if (normalized == null)
            return;

        ByPlayerId[playerId] = normalized;
        ByPeerId[peerId] = normalized;
    }

    public static void UnbindPeer(int peerId)
    {
        ByPeerId.TryRemove(peerId, out _);
    }

    public static string? Resolve(int playerId, int peerId)
    {
        if (ByPlayerId.TryGetValue(playerId, out var byPlayer))
            return byPlayer;
        if (ByPeerId.TryGetValue(peerId, out var byPeer))
            return byPeer;
        return null;
    }

    public static string? NormalizeSteamId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var s = raw.Trim();
        if (ulong.TryParse(s, out var id) && id > 0)
            return id.ToString();

        // CSteamID.ToString() 等格式兜底: 提取连续数字
        var digits = new string(s.Where(char.IsDigit).ToArray());
        if (digits.Length >= 15 && ulong.TryParse(digits, out var parsed) && parsed > 0)
            return parsed.ToString();

        return null;
    }
}
