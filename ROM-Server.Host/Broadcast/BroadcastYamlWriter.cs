using System.Text;

namespace ROMServer.Host;

internal static class BroadcastYamlWriter
{
    private const string Header = """
        # ROM-Server.Broadcast.yaml - 定时全服公告
        #
        # enabled: 是否启用定时公告模块
        # intervalSeconds: 发送间隔 (秒), 最小 30
        # sender: 公告发信人显示名 (可与 Host 的 chatSenderName 不同)
        # messageType: WorldEvent / DeveloperInfo / Normal 等
        # silent: true = 无提示音
        # messages: 多条公告轮播, 每条可用 text 或 lines
        #   RichText: /c[#RRGGBB]文字/cd  /n 换行
        #   占位符: {online} 当前在线人数
        #
        """;

    public static void Save(string path, BroadcastConfig config)
    {
        var sb = new StringBuilder();
        sb.Append(Header);
        sb.AppendLine($"enabled: {config.Enabled.ToString().ToLowerInvariant()}");
        sb.AppendLine($"intervalSeconds: {config.IntervalSeconds}");
        sb.AppendLine($"sender: {config.Sender}");
        sb.AppendLine($"messageType: {config.MessageType}");
        sb.AppendLine($"silent: {config.Silent.ToString().ToLowerInvariant()}");
        sb.AppendLine("messages:");

        if (config.Messages is { Count: > 0 })
        {
            foreach (var msg in config.Messages)
            {
                sb.AppendLine("  -");
                if (msg.Lines is { Count: > 0 })
                {
                    sb.AppendLine("    lines:");
                    foreach (var line in msg.Lines)
                        sb.AppendLine($"      - \"{EscapeYaml(line)}\"");
                }
                else if (!string.IsNullOrEmpty(msg.Text))
                {
                    sb.AppendLine($"    text: \"{EscapeYaml(msg.Text)}\"");
                }
            }
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static string EscapeYaml(string value)
        => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
