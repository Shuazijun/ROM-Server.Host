using System.Text;

namespace ROMServer.Host;

internal static class AdminYamlWriter
{
    private const string Header = """
        # ROM-Server.Admin.yaml - 管理员与临时认证配置
        #
        # [SteamID 认证] 当前暂时无效: IP/LiteNetLib 直连无法获取 SteamID,
        #                 admins 列表中的 steamId 条目暂不会生效.
        # [authKeys]     临时认证密钥列表 (数量不限), 每项对应一个角色等级:
        #                 进服执行 .auth <角色> <密钥>  例: .auth mod <key>
        #                 角色别名: mod=moderator, super=superadmin
        #                 phrase 至少 8 位; 留空则启动时自动生成 16 位并打印到控制台
        #                 断线失效, 不写入 admins 列表
        #
        """;

    public static void Save(string path, AdminsConfig config)
    {
        var sb = new StringBuilder();
        sb.Append(Header);
        sb.AppendLine($"defaultRole: {config.DefaultRole}");
        sb.AppendLine("authKeys:");

        if (config.AuthKeys.Count == 0)
        {
            sb.AppendLine("  []");
        }
        else
        {
            foreach (var key in config.AuthKeys)
            {
                sb.AppendLine("  - role: " + key.Role);
                sb.AppendLine($"    phrase: \"{Escape(key.Phrase)}\"");
                if (!string.IsNullOrWhiteSpace(key.Label))
                    sb.AppendLine($"    label: \"{Escape(key.Label!)}\"");
            }
        }

        sb.AppendLine("admins:");

        if (config.Admins.Count == 0)
            sb.AppendLine("  []");
        else
        {
            foreach (var entry in config.Admins)
            {
                sb.AppendLine("  - role: " + entry.Role);
                sb.AppendLine($"    steamId: \"{Escape(entry.SteamId ?? "")}\"");
            }
        }

        File.WriteAllText(path, sb.ToString());
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
