namespace ROMServer.Host.Commands;

internal static class CommandHelp
{
    public static void PrintConsoleHelp()
    {
        foreach (var line in BuildConsoleLines())
            Console.WriteLine(line);
    }

    public static string BuildInGame(PermissionLevel level)
        => string.Join("\n", BuildInGameLines(level));

    private static IEnumerable<string> BuildConsoleLines()
    {
        yield return "[ROM-Server] ========== 游戏内指令 (完整列表) ==========";
        foreach (var line in BuildInGameLines(PermissionLevel.SuperAdmin))
            yield return line;
        yield return "";
        yield return "[ROM-Server 控制台扩展]";
        yield return "  say <消息>              全服公告";
        yield return "  online / who            在线玩家(含ID)";
        yield return "  kick <玩家|ID>          按玩家踢出 (或 kick <IP> 原版)";
        yield return "  god / kill / heal <玩家|ID>  须指定玩家 (god 含穿墙)";
        yield return "  healall                 治疗所有在线玩家";
        yield return "  tp <玩家A> <玩家B>      传送 A 到 B";
        yield return "  tphere <被传送> <目标>   传送至目标身边";
        yield return "  give <玩家|ID> <物品> [数量]  (默认 1)";
        yield return "  speed <玩家|ID> [1-10]  (默认 1)";
        yield return "  rmreload                  重载全部配置文件";
        yield return "  ban <目标> [原因]       封禁(名/IP/Steam)";
        yield return "  banall <玩家|ID> [原因] 封禁名+IP";
        yield return "  banip <IP> [原因]       封禁 IP";
        yield return "  unban / unbanip / banlist";
        yield return "  (无玩家参数时将提示用法; tpa/spawn/i 等仅游戏内可用)";
        yield return "";
        yield return "[原版控制台]";
        yield return "  help / ?          显示本帮助";
        yield return "  list              在线玩家";
        yield return "  save / quicksave  保存世界";
        yield return "  stop / quickstop  停止服务器";
        yield return "  kick <IP>         按 IP 踢出 (玩家名见上方 ROM kick)";
        yield return "  netstat / lognetstat";
    }

    private static IEnumerable<string> BuildInGameLines(PermissionLevel level)
    {
        yield return "[玩家 - 传送]";
        yield return "  .tpa <玩家>       请求传送到对方";
        yield return "  .tpahere <玩家>   请求对方传送到你";
        yield return "  .tpaccept [玩家]  同意请求";
        yield return "  .tpdeny [玩家]    拒绝请求";
        yield return "  .tpacancel        取消请求 (别名 .tpac)";
        yield return $"  .spawn            传送到出生点 (冷却 {PlayerCommandConfig.TeleportCooldownSeconds}s)";
        yield return "";
        yield return "[通用]";
        yield return "  .help / .?        显示可用指令";
        yield return "  (游戏内指令前缀为 .)";
        yield return "  .whoami / .me      查看身份";
        yield return "  .auth <角色> <密钥> 临时管理认证 (IP 直连)";
        yield return "  .worldseed         原版世界种子";

        if (level < PermissionLevel.Moderator)
            yield break;

        yield return "";
        yield return "[管理 - Moderator+]";
        yield return "  .online / .list / .who   在线列表";
        yield return "  .kick <玩家>             踢出玩家";

        if (level < PermissionLevel.Admin)
            yield break;

        yield return "";
        yield return "[管理 - Admin]";
        yield return "  .tp <玩家> | .tp <A> <B> | .tphere <玩家|@all>";
        yield return "  .setspawn                 设置出生点";
        yield return "  .god [玩家]               上帝模式 (含穿墙/免击中)";
        yield return "  .kill [玩家]              击杀";
        yield return "  .heal [玩家]              满血满体力";
        yield return "  .healall                  治疗所有在线玩家";
        yield return "  .give <玩家> <物品ID> [数量]  给予物品 (默认 1)";
        yield return "  .item <物品ID> [数量]        给自己物品";
        yield return "  .say <消息>               全服公告 (支持双引号)";
        yield return "  .ban <目标> [原因]        封禁(名/Steam/IP)";
        yield return "  .banall <玩家> [原因]      封禁角色名+IP(+Steam)";
        yield return "  .banip <IP> [原因]        封禁 IP";
        yield return "  .unban <目标>              解封";
        yield return "  .unbanip <IP>             解封 IP";
        yield return "  .banlist                   查看封禁列表";
        yield return "  .speed [1-10]              设置自己速度 (默认 1)";
        yield return "  .speed <玩家|ID> [1-10]    设置他人速度 (默认 1)";
        yield return "  .rmreload                  重载全部配置文件";
    }
}
