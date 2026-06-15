using CandideServer.EventBus;
using CandideServer.MessageModels;
using CandideServer.ServerServices;
using HarmonyLib;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(ChatLogServerService), nameof(ChatLogServerService.OnReceive_PlayerChatCommandMessage))]
internal static class ChatCommandPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PlayerChatLogCommandMessage msg, EventBusArgs args)
    {
        try
        {
            if (CommandRouter.TryHandle(msg, args))
                return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ROM-Server] Command error: {ex}");
            ChatReply.ToPeer(args.Peer, "指令执行失败,请查看服务器日志.");
            return false;
        }

        return true;
    }
}
