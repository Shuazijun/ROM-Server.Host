using System.Globalization;
using System.Text;

namespace ROMServer.Host;

internal static class PlayerYamlWriter
{
    private const string Header = """
        # ROM-Server.Player.yaml - 玩家指令配置
        #
        # tpaRequestTimeoutSeconds: TPA 请求有效期 (秒)
        # teleportCooldownSeconds:  .spawn / TPA 成功传送后的使用冷却 (秒)
        # spawn: 出生点 (.setspawn 设置), configured 为 true 时 .spawn 可用
        #
        """;

    public static void Save(string path, PlayerCommandSettings settings)
    {
        var spawn = settings.Spawn ?? new SpawnPointSettings();
        var sb = new StringBuilder();
        sb.Append(Header);
        sb.AppendLine($"tpaRequestTimeoutSeconds: {settings.TpaRequestTimeoutSeconds}");
        sb.AppendLine($"teleportCooldownSeconds: {settings.TeleportCooldownSeconds}");
        sb.AppendLine("spawn:");
        sb.AppendLine($"  configured: {spawn.Configured.ToString().ToLowerInvariant()}");
        sb.AppendLine($"  worldId: \"{Escape(spawn.WorldId)}\"");
        sb.AppendLine($"  x: {spawn.X.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"  y: {spawn.Y.ToString(CultureInfo.InvariantCulture)}");
        sb.AppendLine($"  z: {spawn.Z.ToString(CultureInfo.InvariantCulture)}");
        File.WriteAllText(path, sb.ToString());
    }

    private static string Escape(string value) => value.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
