using System.Reflection;
using System.Runtime.Loader;

namespace ROMServer.Host;

internal static class ServerAssemblyLoader
{
    public static void Install(string serverRoot)
    {
        var resolvers = new List<AssemblyDependencyResolver>();
        foreach (var anchor in new[] { "Server.dll", "CandideServer.dll" })
        {
            var path = Path.Combine(serverRoot, anchor);
            if (File.Exists(path))
                resolvers.Add(new AssemblyDependencyResolver(path));
        }

        AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
        {
            var assemblyName = new AssemblyName(args.Name);

            foreach (var resolver in resolvers)
            {
                var resolved = resolver.ResolveAssemblyToPath(assemblyName);
                if (resolved != null && File.Exists(resolved))
                    return AssemblyLoadContext.Default.LoadFromAssemblyPath(resolved);
            }

            var simpleName = assemblyName.Name;
            if (string.IsNullOrEmpty(simpleName))
                return null;

            // Steamworks.NET: root copy is often the reference assembly (lib/), not runnable
            if (string.Equals(simpleName, "Steamworks.NET", StringComparison.Ordinal))
            {
                var ridPath = TryResolveRuntimeDll(serverRoot, simpleName);
                return ridPath != null
                    ? AssemblyLoadContext.Default.LoadFromAssemblyPath(ridPath)
                    : null;
            }

            var rootPath = Path.Combine(serverRoot, simpleName + ".dll");
            return File.Exists(rootPath)
                ? AssemblyLoadContext.Default.LoadFromAssemblyPath(rootPath)
                : null;
        };
    }

    private static string? TryResolveRuntimeDll(string serverRoot, string assemblyName)
    {
        var rid = GetRuntimeIdentifier();
        foreach (var tfm in new[] { "netstandard2.1", "net8.0", "net6.0", "netstandard2.0" })
        {
            var path = Path.Combine(serverRoot, "runtimes", rid, "lib", tfm, assemblyName + ".dll");
            if (File.Exists(path))
                return path;
        }

        return null;
    }

    private static string GetRuntimeIdentifier()
    {
        if (OperatingSystem.IsWindows())
            return Environment.Is64BitProcess ? "win-x64" : "win-x86";
        if (OperatingSystem.IsLinux())
            return Environment.Is64BitProcess ? "linux-x64" : "linux-x86";
        if (OperatingSystem.IsMacOS())
            return Environment.Is64BitProcess ? "osx-x64" : "osx-x86";
        return "linux-x64";
    }
}
