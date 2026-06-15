using System.Net;
using CandideServer.Server.Network;
using LiteNetLib;
using Riptide.Transports.Udp;

namespace ROMServer.Host;

internal static class PlayerIpResolver
{
    public static IPAddress? FromPeer(ConnectedPeer peer)
    {
        if (peer.Peer != null)
            return peer.Peer.Address;

        var connection = peer.Connection;
        if (connection is UdpConnection udp)
            return udp.RemoteEndPoint.Address;

        return null;
    }

    public static string? ToString(ConnectedPeer peer)
    {
        var address = FromPeer(peer);
        return address?.ToString();
    }
}
