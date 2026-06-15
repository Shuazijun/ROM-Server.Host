using CandideServer.EventBus;
using CandideServer.Models.Player;
using CandideServer.ServerServices;

namespace ROMServer.Host;

internal static class PlayerResolver
{
    public static PlayerIdentity FromJoined(
        ServerPlayerCharacter character,
        ServerJoinedPlayerModel joined,
        EventBusArgs args)
    {
        var steamId = PlayerSteamResolver.Resolve(joined.Id, args.Peer);
        return new PlayerIdentity(character.Character.Name, joined.Id, steamId);
    }
}
