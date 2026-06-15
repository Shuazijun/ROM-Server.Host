using System.Reflection;
using HarmonyLib;

namespace ROMServer.Host.Patches;

/// <summary>将进程内 DateTime.UtcNow 读取转换为本地时间 (不调用 DateTime.Now, 避免与 Harmony 递归).</summary>
[HarmonyPatch]
internal static class DateTimeUtcNowPatch
{
    [ThreadStatic]
    private static int _depth;

    [HarmonyTargetMethod]
    private static MethodBase TargetMethod()
        => AccessTools.PropertyGetter(typeof(DateTime), nameof(DateTime.UtcNow))!;

    [HarmonyPostfix]
    public static void Postfix(ref DateTime __result)
    {
        if (_depth > 0)
            return;

        __result = TimeZoneInfo.ConvertTimeFromUtc(__result, TimeZoneInfo.Local);
    }

    internal static DateTime LocalNow()
    {
        _depth++;
        try
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.Local);
        }
        finally
        {
            _depth--;
        }
    }
}
