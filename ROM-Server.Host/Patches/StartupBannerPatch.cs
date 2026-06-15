using HarmonyLib;
using ROMServer.Host.Util;

namespace ROMServer.Host.Patches;

/// <summary>在 BaseServer 输出 "Server ready..." 后打印免责声明.</summary>
[HarmonyPatch(typeof(Console), nameof(Console.WriteLine), new[] { typeof(string) })]
internal static class StartupBannerPatch
{
    private const string ReadyMarker = "Server ready...";

    [HarmonyPostfix]
    public static void Postfix(string? value)
    {
        if (value == ReadyMarker)
            StartupBanner.TryPrintOnce();
    }
}
