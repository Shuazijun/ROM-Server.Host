using System.Text;

namespace ROMServer.Host;

internal static class BanYamlWriter
{
    private const string Header = """
        # ROM-Server.Ban.yaml - 封禁列表 (Banlist)
        #
        # 每条记录可包含多个维度: playerNames / ipAddresses / steamIds
        # banall 会同时写入角色名 + IP (+ SteamID 若可识别)
        # expiresAt 留空表示永久封禁 (UTC ISO-8601)
        #
        """;

    public static void Save(string path, BanlistConfig config)
    {
        var sb = new StringBuilder();
        sb.Append(Header);
        sb.AppendLine("bans:");

        if (config.Bans.Count == 0)
        {
            sb.AppendLine("  []");
        }
        else
        {
            foreach (var ban in config.Bans)
            {
                sb.AppendLine($"  - id: \"{Escape(ban.Id)}\"");
                WriteStringList(sb, "playerNames", ban.PlayerNames);
                WriteStringList(sb, "ipAddresses", ban.IpAddresses);
                WriteStringList(sb, "steamIds", ban.SteamIds);
                if (!string.IsNullOrWhiteSpace(ban.Reason))
                    sb.AppendLine($"    reason: \"{Escape(ban.Reason)}\"");
                sb.AppendLine($"    bannedAt: \"{ban.BannedAt:O}\"");
                if (!string.IsNullOrWhiteSpace(ban.BannedBy))
                    sb.AppendLine($"    bannedBy: \"{Escape(ban.BannedBy)}\"");
                if (ban.ExpiresAt.HasValue)
                    sb.AppendLine($"    expiresAt: \"{ban.ExpiresAt.Value:O}\"");
            }
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static void WriteStringList(StringBuilder sb, string key, List<string> values)
    {
        if (values.Count == 0)
        {
            sb.AppendLine($"    {key}: []");
            return;
        }

        sb.AppendLine($"    {key}:");
        foreach (var value in values)
            sb.AppendLine($"      - \"{Escape(value)}\"");
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
