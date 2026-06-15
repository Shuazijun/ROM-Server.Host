using CandideServer.EventBus;
using CandideServer.MessageModels;
using CandideServer.Models;
using CandideServer.Server.Network;
using CandideServer.ServerServices;

namespace ROMServer.Host;

internal static class ChatReply
{
    public static void ToPeer(ConnectedPeer peer, string text, string? sender = null)
    {
        ChatLogServerService.SendChatLogMessage(
            ChatLogMessage.DirectText(text, ChatMessageType.DeveloperInfo, sender ?? HostConfig.ChatSenderName),
            peer);
    }

    public static void Broadcast(string text, string? sender = null)
    {
        ChatLogServerService.SendChatLogMessage(
            ChatLogMessage.DirectText(text, ChatMessageType.DeveloperInfo, sender ?? HostConfig.ChatSenderName));
    }
}
