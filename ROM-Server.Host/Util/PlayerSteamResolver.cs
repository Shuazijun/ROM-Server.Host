using System.Reflection;
using CandideServer.Server.Network;

namespace ROMServer.Host;

internal static class PlayerSteamResolver
{
    public static string? FromPeer(ConnectedPeer peer)
    {
        var fromConnection = FromSteamConnection(peer);
        if (fromConnection != null)
            return fromConnection;

        return null;
    }

    public static string? Resolve(int playerId, ConnectedPeer peer, string? loginExternalId = null)
    {
        return PlayerSteamRegistry.Resolve(playerId, peer.Id)
               ?? PlayerSteamRegistry.NormalizeSteamId(loginExternalId)
               ?? FromPeer(peer);
    }

    private static string? FromSteamConnection(ConnectedPeer peer)
    {
        var connection = peer.Connection;
        if (connection == null || connection.GetType().Name != "SteamConnection")
            return null;

        var field = connection.GetType().GetField("SteamId", BindingFlags.Instance | BindingFlags.Public);
        if (field == null)
            return null;

        return PlayerSteamRegistry.NormalizeSteamId(field.GetValue(connection)?.ToString());
    }
}
