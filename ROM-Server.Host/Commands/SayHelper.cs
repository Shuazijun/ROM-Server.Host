using CandideServer.MessageModels;
using CandideServer.Models;
using CandideServer.ServerServices;

namespace ROMServer.Host.Commands;

internal static class SayHelper
{
    public static bool TryBroadcast(string? rawMessage, out string? error)
    {
        if (!QuotedArgumentParser.TryParseMessage(rawMessage, out var message, out error))
            return false;

        Broadcast(message);
        return true;
    }

    public static void Broadcast(string message, string? sender = null)
    {
        ChatLogServerService.SendChatLogMessage(
            ChatLogMessage.DirectText(
                message,
                ChatMessageType.Normal,
                sender ?? HostConfig.ChatSenderName));
    }
}
