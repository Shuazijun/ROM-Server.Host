using System.Collections.Concurrent;

namespace ROMServer.Host;

internal sealed class AdminEntry
{
    public string Role { get; set; } = PermissionNames.Player;
    public string? SteamId { get; set; }
}

internal sealed class AdminsConfig
{
    public string DefaultRole { get; set; } = PermissionNames.Player;
    public List<AuthKeyEntry> AuthKeys { get; set; } = new();

    // 旧版字段, 读取后迁移到 authKeys, 保存时不再写出
    public string AuthPhrase { get; set; } = "";
    public string TempAuthRole { get; set; } = PermissionNames.Admin;

    public List<AdminEntry> Admins { get; set; } = new();
}

internal static class PermissionService
{
    private static readonly object Sync = new();
    private static string _configPath = "";
    private static DateTime _lastWrite = DateTime.MinValue;
    private static AdminsConfig _config = new();
    private static readonly ConcurrentDictionary<string, PermissionLevel> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<AuthKeyEntry> AuthKeys => _config.AuthKeys;

    public static void Initialize(string serverRoot)
    {
        _configPath = YamlConfig.EnsureYamlPath<AdminsConfig>(
            serverRoot, ConfigFiles.Admin, ConfigFiles.LegacyAdmin);

        if (!File.Exists(_configPath))
        {
            _config = new AdminsConfig();
            NormalizeAuthKeys();
            NotifyAuthKeyChanges(TryFixInvalidAuthKeys());
        }
        else
        {
            Reload(force: true);
        }

        var valid = _config.Admins.Count(a => !string.IsNullOrWhiteSpace(a.SteamId));
        var roles = string.Join(", ", _config.AuthKeys.Select(k => k.Role).Distinct());
        Console.WriteLine(
            $"[ROM-Server] Permissions: authKeys({ _config.AuthKeys.Count}) [{roles}], steamId list inactive, {valid} admin entries, config={_configPath}");
    }

    public static PermissionLevel GetLevel(PlayerIdentity identity)
    {
        Reload(force: false);

        if (TempAuthService.TryGetLevel(identity.PlayerId, out var temp))
            return temp;

        if (!identity.HasSteamId)
            return PermissionNames.Parse(_config.DefaultRole);

        return Cache.GetOrAdd(identity.SteamId!, _ => ResolveLevel(identity.SteamId!));
    }

    public static bool TryAuthenticate(
        int playerId,
        string? roleArg,
        string phrase,
        out PermissionLevel granted,
        out string? error)
    {
        Reload(force: false);
        return TempAuthService.TryAuthenticate(playerId, roleArg, phrase, _config.AuthKeys, out granted, out error);
    }

    public static bool HasLevel(PlayerIdentity identity, PermissionLevel required)
        => GetLevel(identity) >= required;

    public static bool TryRequireSteam(PlayerIdentity identity, out string? message)
    {
        if (identity.HasSteamId)
        {
            message = null;
            return true;
        }

        message = "未识别 SteamID.可使用 .auth <角色> <密钥> 获取临时管理权限.";
        return false;
    }

    private static void Reload(bool force)
    {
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
                _config = YamlConfig.Load<AdminsConfig>(_configPath) ?? new AdminsConfig();
                NormalizeAuthKeys();
                _lastWrite = write;
                Cache.Clear();
                NotifyAuthKeyChanges(TryFixInvalidAuthKeys());
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROM-Server] WARN: failed to reload {ConfigFiles.Admin}: {ex.Message}");
            }
        }
    }

    public static string ForceReload()
    {
        Reload(force: true);
        var valid = _config.Admins.Count(a => !string.IsNullOrWhiteSpace(a.SteamId));
        return $"Admin: ok (authKeys={_config.AuthKeys.Count}, steamAdmins={valid})";
    }

    private static void NormalizeAuthKeys()
    {
        if (_config.AuthKeys.Count > 0)
            return;

        if (!string.IsNullOrWhiteSpace(_config.AuthPhrase) || _config.TempAuthRole != PermissionNames.Admin)
        {
            _config.AuthKeys.Add(new AuthKeyEntry
            {
                Role = string.IsNullOrWhiteSpace(_config.TempAuthRole) ? PermissionNames.Admin : _config.TempAuthRole,
                Phrase = _config.AuthPhrase
            });
            return;
        }

        _config.AuthKeys.Add(new AuthKeyEntry { Role = PermissionNames.Admin, Phrase = "" });
    }

    private static PermissionLevel ResolveLevel(string steamId)
    {
        var normalized = PlayerSteamRegistry.NormalizeSteamId(steamId);
        if (normalized == null)
            return PermissionNames.Parse(_config.DefaultRole);

        PermissionLevel best = PermissionNames.Parse(_config.DefaultRole);

        foreach (var entry in _config.Admins)
        {
            var entryId = PlayerSteamRegistry.NormalizeSteamId(entry.SteamId);
            if (entryId == null || !string.Equals(entryId, normalized, StringComparison.Ordinal))
                continue;

            var level = PermissionNames.Parse(entry.Role);
            if (level > best)
                best = level;
        }

        return best;
    }

    /// <returns>是否有密钥被生成/重置</returns>
    private static bool TryFixInvalidAuthKeys()
    {
        var changed = false;

        foreach (var key in _config.AuthKeys)
        {
            if (!string.IsNullOrWhiteSpace(key.Phrase) && AuthPhraseHelper.IsValid(key.Phrase))
                continue;

            key.Phrase = AuthPhraseHelper.Generate();
            changed = true;
        }

        if (!changed)
            return false;

        SaveConfig();
        return true;
    }

    private static void NotifyAuthKeyChanges(bool keysChanged)
    {
        if (!keysChanged)
            return;

        Console.WriteLine($"[ROM-Server] Auth keys updated in {ConfigFiles.Admin} (.auth <role> <key>):");
        foreach (var key in _config.AuthKeys)
        {
            var label = string.IsNullOrWhiteSpace(key.Label) ? "" : $" ({key.Label})";
            Console.WriteLine($"  {key.Role}{label}: {key.Phrase}");
        }
    }

    private static void SaveConfig()
    {
        try
        {
            AdminYamlWriter.Save(_configPath, _config);
            _lastWrite = File.GetLastWriteTimeUtc(_configPath);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ROM-Server] WARN: failed to save {ConfigFiles.Admin}: {ex.Message}");
        }
    }
}
