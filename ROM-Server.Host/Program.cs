using System.Reflection;
using System.Runtime.Loader;
using HarmonyLib;
using ROMServer.Host.Util;

namespace ROMServer.Host;

internal static class Program
{
    private const string HarmonyId = "com.romserver.host";

    public static int Main(string[] args)
    {
        var bootstrapRoot = ServerRootLocator.Resolve(args);
        HostConfig.Initialize(bootstrapRoot);
        var serverRoot = HostConfig.ServerRoot;
        Directory.SetCurrentDirectory(serverRoot);
        ServerAssemblyLoader.Install(serverRoot);
        ServerFileLog.Install(serverRoot);

        Console.WriteLine($"[ROM-Server] Root: {serverRoot}");
        Console.WriteLine("[ROM-Server] Loading CandideServer...");
        var candideServer = AssemblyLoadContext.Default.LoadFromAssemblyPath(
            Path.Combine(serverRoot, "CandideServer.dll"));

        Console.WriteLine("[ROM-Server] Applying Harmony patches...");
        var harmony = new Harmony(HarmonyId);
        harmony.PatchAll(typeof(Program).Assembly);
        Console.WriteLine($"[ROM-Server] Timezone: {TimeZoneInfo.Local.Id} ({Util.LocalTime.GetTzAbbrev()})");

        PermissionService.Initialize(serverRoot);
        BanService.Initialize(serverRoot);
        PlayerCommandConfig.Initialize(serverRoot);
        MotdService.Initialize(serverRoot);
        BroadcastService.Initialize(serverRoot);
        CommandRouter.Initialize();

        Console.WriteLine("[ROM-Server] Starting vanilla Server.Program.Main...");
        var serverAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(
            Path.Combine(serverRoot, "Server.dll"));
        var programType = serverAssembly.GetType("Server.Program", throwOnError: true)!;
        var main = programType.GetMethod("Main", BindingFlags.Public | BindingFlags.Static)
                   ?? throw new MissingMethodException("Server.Program.Main not found");

        main.Invoke(null, new object[] { args });
        return 0;
    }
}
