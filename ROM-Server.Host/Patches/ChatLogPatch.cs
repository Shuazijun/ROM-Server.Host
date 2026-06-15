using CandideServer;
using CandideServer.MessageModels;
using CandideServer.Models;
using HarmonyLib;
using ROMServer.Host.Util;

namespace ROMServer.Host.Patches;

[HarmonyPatch(typeof(ChatLog))]
internal static class ChatLogPatch
{
    private static void AppendAndLog(ChatLog instance, DateTime timestamp, string line)
    {
        instance.Messages.Add(new ChatMessageLogModel(timestamp, line));
        if (ServerGlobals.StandAlone)
        {
            var formatted = RichTextConsoleFormatter.FormatForConsole(line);
            Console.WriteLine($"[CHAT][{LocalTime.FormatChat(timestamp)}] {formatted}");
        }
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(ChatLog.AddServer))]
    public static bool AddServerPrefix(ChatLog __instance, ChatLogMessage message)
    {
        var text = __instance.IsUnlocalized ? message.GetDebugText() : message.GetTranslation();
        var sender = message.Sender;
        var line = string.IsNullOrWhiteSpace(sender) ? text : $"{sender}: {text}";
        AppendAndLog(__instance, LocalTime.Now, line);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(ChatLog.Add), typeof(PlayerChatLogMessage))]
    public static bool AddPlayerPrefix(ChatLog __instance, PlayerChatLogMessage message)
    {
        var text = __instance.IsUnlocalized ? message.Message.GetDebugText() : message.Message.GetTranslation();
        var playerName = message.PlayerName;
        var line = string.IsNullOrWhiteSpace(playerName) ? text : $"{playerName}: {text}";
        AppendAndLog(__instance, message.DateTime, line);
        return false;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(ChatLog.Add), typeof(ChatMessageLogModel))]
    public static bool AddModelPrefix(ChatLog __instance, ChatMessageLogModel message)
    {
        AppendAndLog(__instance, message.TimeStamp, message.Message);
        return false;
    }
}
