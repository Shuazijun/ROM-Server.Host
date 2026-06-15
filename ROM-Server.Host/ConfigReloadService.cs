namespace ROMServer.Host;

/// <summary>强制重载全部 ROM-Server 配置文件.</summary>
internal static class ConfigReloadService
{
    public static IReadOnlyList<string> ReloadAll()
    {
        return
        [
            HostConfig.ForceReload(),
            PermissionService.ForceReload(),
            BanService.ForceReload(),
            PlayerCommandConfig.ForceReload(),
            MotdService.ForceReload(),
            BroadcastService.ForceReload()
        ];
    }
}
