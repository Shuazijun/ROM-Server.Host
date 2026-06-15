namespace ROMServer.Host.Util;

/// <summary>本地时区时间格式化,供控制台与聊天日志使用.</summary>
internal static class LocalTime
{
    public static DateTime Now => Patches.DateTimeUtcNowPatch.LocalNow();

    public static string FormatChat(DateTime time) => $"{time:HH:mm:ss} {GetTzAbbrev()}";

    public static string FormatLog(DateTime time) => $"{time:yyyy-MM-ddTHH:mm:ss} {GetTzAbbrev()}";

    public static string GetTzAbbrev()
    {
        var tz = TimeZoneInfo.Local;
        var id = tz.Id;

        if (id.Contains("Shanghai", StringComparison.OrdinalIgnoreCase)
            || id.Contains("Chongqing", StringComparison.OrdinalIgnoreCase)
            || id.Contains("Hong_Kong", StringComparison.OrdinalIgnoreCase)
            || tz.StandardName.Contains("China", StringComparison.OrdinalIgnoreCase))
            return "CST";

        if (id.Equals("UTC", StringComparison.OrdinalIgnoreCase))
            return "UTC";

        var offset = tz.GetUtcOffset(Now);
        if (offset == TimeSpan.Zero)
            return "UTC";

        var totalHours = offset.TotalHours;
        var sign = totalHours >= 0 ? "+" : "";
        if (Math.Abs(totalHours - Math.Truncate(totalHours)) < 0.01)
            return $"UTC{sign}{(int)totalHours}";

        return $"UTC{sign}{totalHours:0.##}";
    }
}
