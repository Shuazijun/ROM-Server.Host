namespace ROMServer.Host.Util;

/// <summary>服务器启动完成后的控制台免责声明.</summary>
internal static class StartupBanner
{
    private static int _printed;

    public static void TryPrintOnce()
    {
        if (Interlocked.CompareExchange(ref _printed, 1, 0) != 0)
            return;

        const string bar = "============================================================================";
        foreach (var line in new[]
                 {
                     bar,
                     " ROM-Server.Host - 非官方Linux服务端拓展模块",
                     bar,
                     " 本项目为实验性社区补丁, 与 Beartwigs 及 Romestead 无关.",
                     " 开发者: Shuazi (反编译分析 + Harmony 补丁宿主)",
                     " 联系 QQ: 1773838406",
                     "",
                     " 风险提示与免责:",
                     " - 游戏更新可能导致补丁失效或异常, 请自行修复(代码未混淆,可自行反编译)",
                     " - 不提供任何担保; 开发者不对数据丢失/崩服/炸档等承担责任",
                     " - 仅供学习研究与多人模式指令扩展, 请遵守游戏 EULA 与服务条款",
                     "",
                     " 游戏版权及商标归原开发商/发行商所有.",
                     bar
                 })
        {
            Console.WriteLine($"[ROM-Server] {line}");
        }
    }
}
