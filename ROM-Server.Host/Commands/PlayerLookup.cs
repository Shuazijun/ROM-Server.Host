using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

internal static class PlayerLookup
{
    public static bool TryFind(string name, out ServerJoinedPlayerModel player)
    {
        foreach (var joined in PlayerServerService.JoinedPlayers.Values)
        {
            if (string.Equals(joined.CharacterModel.Character.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                player = joined;
                return true;
            }
        }

        player = null!;
        return false;
    }

    public static bool TryFindById(int playerId, out ServerJoinedPlayerModel player)
    {
        return PlayerServerService.JoinedPlayers.TryGetValue(playerId, out player!);
    }

    public static bool TryResolve(string token, out ServerJoinedPlayerModel player)
    {
        if (int.TryParse(token, out var id) && TryFindById(id, out player))
            return true;

        return TryFind(token, out player);
    }

    public static ServerJoinedPlayerModel? FindOnline(int playerId)
    {
        return PlayerServerService.JoinedPlayers.TryGetValue(playerId, out var player) ? player : null;
    }
}
