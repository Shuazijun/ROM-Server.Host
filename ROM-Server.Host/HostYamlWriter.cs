using System.Text;

namespace ROMServer.Host;

internal static class HostYamlWriter
{
    private const string Header = """
        # ROM-Server.Host.yaml - 宿主运行配置
        #
        # serverRoot: 专用服根目录 (含 Server.dll). 留空则启动时自动检测并写回.
        # fileLogEnabled: 是否将控制台输出写入 Logs/ 目录
        # logMaxMb: 单日志文件上限 (MB), 超限后停止写入并通知管理员
        # chatSenderName: 指令回复、say 等系统消息的统一发信人
        # [CHAT] 控制台始终输出纯文本 (已剥离 RichText 标记, 无 ANSI 彩色)
        #
        """;

    public static void Save(string path, HostSettings settings)
    {
        var sb = new StringBuilder();
        sb.Append(Header);
        sb.AppendLine($"serverRoot: \"{Escape(settings.ServerRoot)}\"");
        sb.AppendLine($"fileLogEnabled: {settings.FileLogEnabled.ToString().ToLowerInvariant()}");
        sb.AppendLine($"logMaxMb: {settings.LogMaxMb}");
        sb.AppendLine($"chatSenderName: {settings.ChatSenderName}");
        File.WriteAllText(path, sb.ToString());
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
