using Microsoft.Xna.Framework;

namespace ROMServer.Host;

internal sealed class SpawnPointSettings
{
    public bool Configured { get; set; }
    public string WorldId { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }
}

internal sealed class PlayerCommandSettings
{
    public int TpaRequestTimeoutSeconds { get; set; } = 60;
    public int TeleportCooldownSeconds { get; set; } = 60;
    public SpawnPointSettings Spawn { get; set; } = new();
}

internal static class PlayerCommandConfig
{
    private const int DefaultTimeoutSeconds = 60;
    private const int DefaultCooldownSeconds = 60;

    private static readonly object Sync = new();
    private static string _configPath = "";
    private static DateTime _lastWrite = DateTime.MinValue;
    private static PlayerCommandSettings _settings = new();

    public static TimeSpan TpaRequestTimeout =>
        TimeSpan.FromSeconds(_settings.TpaRequestTimeoutSeconds > 0
            ? _settings.TpaRequestTimeoutSeconds
            : DefaultTimeoutSeconds);

    public static int TeleportCooldownSeconds =>
        _settings.TeleportCooldownSeconds > 0
            ? _settings.TeleportCooldownSeconds
            : DefaultCooldownSeconds;

    public static bool IsSpawnConfigured => _settings.Spawn.Configured;

    public static void Initialize(string serverRoot)
    {
        _configPath = Path.Combine(serverRoot, ConfigFiles.Player);
        Reload(force: true);

        if (!File.Exists(_configPath))
            Save();

        Console.WriteLine(
            $"[ROM-Server] Player commands: tpaTimeout={TpaRequestTimeout.TotalSeconds:0}s, " +
            $"teleportCooldown={TeleportCooldownSeconds}s, spawn={(_settings.Spawn.Configured ? "set" : "unset")}, " +
            $"config={_configPath}");
    }

    public static bool TryGetSpawnPoint(out Vector3 position, out Guid worldId)
    {
        Reload(force: false);
        position = default;
        worldId = default;

        if (!_settings.Spawn.Configured)
            return false;

        if (!Guid.TryParse(_settings.Spawn.WorldId, out worldId))
            return false;

        position = new Vector3(_settings.Spawn.X, _settings.Spawn.Y, _settings.Spawn.Z);
        return true;
    }

    public static bool TrySetSpawn(Vector3 position, Guid worldId)
    {
        lock (Sync)
        {
            _settings.Spawn = new SpawnPointSettings
            {
                Configured = true,
                WorldId = worldId.ToString(),
                X = position.X,
                Y = position.Y,
                Z = position.Z
            };
            Save();
        }

        return true;
    }

    private static void Reload(bool force)
    {
        if (string.IsNullOrEmpty(_configPath))
            return;

        if (!File.Exists(_configPath))
            return;

        var write = File.GetLastWriteTimeUtc(_configPath);
        if (!force && write <= _lastWrite)
            return;

        lock (Sync)
        {
            write = File.GetLastWriteTimeUtc(_configPath);
            if (!force && write <= _lastWrite)
                return;

            try
            {
                _settings = YamlConfig.Load<PlayerCommandSettings>(_configPath) ?? new PlayerCommandSettings();
                Normalize();
                _lastWrite = write;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROM-Server] WARN: failed to reload {ConfigFiles.Player}: {ex.Message}");
            }
        }
    }

    public static string ForceReload()
    {
        Reload(force: true);
        return $"Player: ok (tpaTimeout={TpaRequestTimeout.TotalSeconds:0}s, " +
               $"teleportCooldown={TeleportCooldownSeconds}s, spawn={(IsSpawnConfigured ? "set" : "unset")})";
    }

    private static void Normalize()
    {
        if (_settings.TpaRequestTimeoutSeconds <= 0)
            _settings.TpaRequestTimeoutSeconds = DefaultTimeoutSeconds;

        if (_settings.TeleportCooldownSeconds <= 0)
            _settings.TeleportCooldownSeconds = DefaultCooldownSeconds;

        _settings.Spawn ??= new SpawnPointSettings();
    }

    private static void Save()
    {
        PlayerYamlWriter.Save(_configPath, _settings);
        _lastWrite = File.Exists(_configPath) ? File.GetLastWriteTimeUtc(_configPath) : DateTime.UtcNow;
    }
}
