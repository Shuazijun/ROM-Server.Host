namespace ROMServer.Host;



/// <summary>启动前引导定位 Server.dll; 最终根目录以 ROM-Server.Host.yaml 为准.</summary>

internal static class ServerRootLocator

{

    public static string Resolve(string[] args)

    {

        foreach (var arg in args)

        {

            if (arg.StartsWith("--rom-server-root=", StringComparison.OrdinalIgnoreCase))

                return Path.GetFullPath(arg["--rom-server-root=".Length..]);

        }



        var hostDir = AppContext.BaseDirectory;

        if (File.Exists(Path.Combine(hostDir, "Server.dll")))

            return hostDir;



        var sibling = Path.GetFullPath(Path.Combine(hostDir, ".."));

        if (File.Exists(Path.Combine(sibling, "Server.dll")))

            return sibling;



        throw new InvalidOperationException(

            "Cannot locate Server.dll. Place ROM-Server.Host next to Server.dll or set serverRoot in ROM-Server.Host.yaml.");

    }

}

