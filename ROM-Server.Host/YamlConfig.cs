using System.Text.Json;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace ROMServer.Host;

internal static class YamlConfig
{
    private static readonly JsonSerializerOptions LegacyJsonOptions = new()
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    private static readonly ISerializer Serializer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
        .Build();

    public static T? Load<T>(string path) where T : class, new()
    {
        if (!File.Exists(path))
            return null;

        return Deserializer.Deserialize<T>(File.ReadAllText(path)) ?? new T();
    }

    public static void Save<T>(string path, T data) =>
        File.WriteAllText(path, Serializer.Serialize(data));

    public static string EnsureYamlPath<T>(string serverRoot, string yamlFileName, string legacyJsonFileName)
        where T : class, new()
    {
        var yamlPath = Path.Combine(serverRoot, yamlFileName);
        if (File.Exists(yamlPath))
            return yamlPath;

        var jsonPath = Path.Combine(serverRoot, legacyJsonFileName);
        if (!File.Exists(jsonPath))
            return yamlPath;

        try
        {
            var json = File.ReadAllText(jsonPath);
            var model = JsonSerializer.Deserialize<T>(json, LegacyJsonOptions) ?? new T();
            WriteMigrated(yamlPath, model);
            Console.WriteLine($"[ROM-Server] Migrated {legacyJsonFileName} -> {yamlFileName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ROM-Server] WARN: failed to migrate {legacyJsonFileName}: {ex.Message}");
        }

        return yamlPath;
    }

    private static void WriteMigrated<T>(string yamlPath, T model)
    {
        switch (model)
        {
            case AdminsConfig admin:
                AdminYamlWriter.Save(yamlPath, admin);
                break;
            case HostSettings host:
                HostYamlWriter.Save(yamlPath, host);
                break;
            default:
                File.WriteAllText(yamlPath, Serializer.Serialize(model));
                break;
        }
    }
}
