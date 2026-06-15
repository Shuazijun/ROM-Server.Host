using System.Net;
using CandideServer.Server;
using CandideServer.Server.Network;
using CandideServer.ServerServices;
using ROMServer.Host.Commands;

namespace ROMServer.Host;

internal static class BanService
{
    private static readonly object Sync = new();
    private static string _configPath = "";
    private static DateTime _lastWrite = DateTime.MinValue;
    private static BanlistConfig _config = new();

    public static void Initialize(string serverRoot)
    {
        _configPath = Path.Combine(serverRoot, ConfigFiles.Ban);
        if (!File.Exists(_configPath))
        {
            _config = new BanlistConfig();
            Save();
        }
        else
        {
            Reload(force: true);
        }

        SyncIpBansToVanilla();
        PruneExpired();
        Console.WriteLine($"[ROM-Server] Banlist: {_config.Bans.Count} record(s), config={_configPath}");
    }

    public static bool IsBanned(string? playerName, string? steamId, IPAddress? ip, out string? reason)
    {
        Reload(force: false);
        reason = null;
        var now = DateTime.UtcNow;

        foreach (var record in _config.Bans)
        {
            if (record.ExpiresAt.HasValue && record.ExpiresAt.Value <= now)
                continue;

            if (ip != null && record.IpAddresses.Any(a => IpEquals(a, ip)))
            {
                reason = FormatReason(record);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(steamId)
                && record.SteamIds.Any(s => SteamEquals(s, steamId)))
            {
                reason = FormatReason(record);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(playerName)
                && record.PlayerNames.Any(n => NameEquals(n, playerName)))
            {
                reason = FormatReason(record);
                return true;
            }
        }

        return false;
    }

    public static bool TryBanIp(string ipText, string? reason, string bannedBy, out string message)
    {
        if (!TryParseIp(ipText, out var ip, out var parseError))
        {
            message = parseError!;
            return false;
        }

        var record = new BanRecord
        {
            IpAddresses = { ip.ToString() },
            Reason = reason,
            BannedBy = bannedBy
        };

        AddRecord(record);
        ApplyVanillaIpBan(ip);
        KickByIp(ip);
        message = $"已封禁 IP: {ip}";
        return true;
    }

    public static bool TryBanTarget(string target, string? reason, string bannedBy, bool includeIp, out string message)
    {
        if (TryParseIp(target, out var ip, out _))
            return TryBanIp(ip!.ToString(), reason, bannedBy, out message);

        var steamId = PlayerSteamRegistry.NormalizeSteamId(target);
        if (steamId != null)
        {
            var record = new BanRecord
            {
                SteamIds = { steamId },
                Reason = reason,
                BannedBy = bannedBy
            };
            AddRecord(record);
            KickBySteamId(steamId);
            message = $"已封禁 SteamID: {steamId}";
            return true;
        }

        if (!PlayerLookup.TryFind(target, out var joined))
        {
            if (includeIp)
            {
                message = $"玩家不在线, 无法执行 banall: {target}";
                return false;
            }

            var offline = new BanRecord
            {
                PlayerNames = { target.Trim() },
                Reason = reason,
                BannedBy = bannedBy
            };
            AddRecord(offline);
            message = $"已封禁角色名(离线): {target}";
            return true;
        }

        var name = joined.CharacterModel.Character.Name;
        var recordOnline = new BanRecord
        {
            PlayerNames = { name },
            Reason = reason,
            BannedBy = bannedBy
        };

        var resolvedSteam = PlayerSteamResolver.Resolve(joined.Id, joined.Peer);
        if (resolvedSteam != null)
            recordOnline.SteamIds.Add(resolvedSteam);

        if (includeIp)
        {
            var playerIp = PlayerIpResolver.FromPeer(joined.Peer);
            if (playerIp == null)
            {
                message = $"无法获取 {name} 的 IP, banall 已取消.";
                return false;
            }

            recordOnline.IpAddresses.Add(playerIp.ToString());
        }

        AddRecord(recordOnline);

        if (recordOnline.IpAddresses.Count > 0
            && TryParseIp(recordOnline.IpAddresses[0], out var banIp, out _))
        {
            ApplyVanillaIpBan(banIp!);
            KickByIp(banIp!);
        }
        else
        {
            BaseServer.Instance.Kick(joined.Peer);
        }

        var parts = new List<string> { $"角色名 {name}" };
        if (recordOnline.SteamIds.Count > 0)
            parts.Add($"SteamID {recordOnline.SteamIds[0]}");
        if (recordOnline.IpAddresses.Count > 0)
            parts.Add($"IP {recordOnline.IpAddresses[0]}");

        message = $"已封禁: {string.Join(", ", parts)}";
        return true;
    }

    public static bool TryUnban(string target, out string message)
    {
        Reload(force: false);

        if (TryParseIp(target, out var ip, out _))
            return TryUnbanIp(ip!.ToString(), out message);

        var steamId = PlayerSteamRegistry.NormalizeSteamId(target);
        var removed = RemoveMatchingRecords(r =>
            (steamId != null && r.SteamIds.Any(s => SteamEquals(s, steamId)))
            || r.PlayerNames.Any(n => NameEquals(n, target)));

        if (!removed)
        {
            message = $"未找到匹配封禁: {target}";
            return false;
        }

        message = $"已解封: {target}";
        return true;
    }

    public static bool TryUnbanIp(string ipText, out string message)
    {
        if (!TryParseIp(ipText, out var ip, out var parseError))
        {
            message = parseError!;
            return false;
        }

        var removed = RemoveMatchingRecords(r => r.IpAddresses.Any(a => IpEquals(a, ip)));
        RemoveVanillaIpBan(ip);

        if (!removed)
        {
            message = $"未找到 IP 封禁: {ip}";
            return false;
        }

        message = $"已解封 IP: {ip}";
        return true;
    }

    public static string FormatBanlist()
    {
        Reload(force: false);
        PruneExpired();

        if (_config.Bans.Count == 0)
            return "[Banlist] 当前无封禁记录.";

        var lines = new List<string> { $"[Banlist] 共 {_config.Bans.Count} 条:" };
        var index = 1;
        foreach (var record in _config.Bans)
        {
            var parts = new List<string>();
            if (record.PlayerNames.Count > 0)
                parts.Add($"名:{string.Join(",", record.PlayerNames)}");
            if (record.IpAddresses.Count > 0)
                parts.Add($"IP:{string.Join(",", record.IpAddresses)}");
            if (record.SteamIds.Count > 0)
                parts.Add($"Steam:{string.Join(",", record.SteamIds)}");

            var extra = string.IsNullOrWhiteSpace(record.Reason) ? "" : $" | {record.Reason}";
            var by = string.IsNullOrWhiteSpace(record.BannedBy) ? "" : $" (by {record.BannedBy})";
            var expires = record.ExpiresAt.HasValue ? $" [至 {record.ExpiresAt.Value:u}]" : "";
            lines.Add($"  {index}. {string.Join(" | ", parts)}{extra}{by}{expires}");
            index++;
        }

        return string.Join("\n", lines);
    }

    private static void AddRecord(BanRecord record)
    {
        lock (Sync)
        {
            _config.Bans.Add(record);
            Save();
        }
    }

    private static bool RemoveMatchingRecords(Func<BanRecord, bool> predicate)
    {
        lock (Sync)
        {
            var removed = _config.Bans.RemoveAll(r => predicate(r)) > 0;
            if (removed)
            {
                Save();
                SyncIpBansToVanilla();
            }

            return removed;
        }
    }

    private static void Reload(bool force)
    {
        if (!File.Exists(_configPath))
            return;

        var writeTime = File.GetLastWriteTimeUtc(_configPath);
        if (!force && writeTime <= _lastWrite)
            return;

        lock (Sync)
        {
            writeTime = File.GetLastWriteTimeUtc(_configPath);
            if (!force && writeTime <= _lastWrite)
                return;

            _config = YamlConfig.Load<BanlistConfig>(_configPath) ?? new BanlistConfig();
            _lastWrite = writeTime;
        }
    }

    public static string ForceReload()
    {
        Reload(force: true);
        PruneExpired();
        SyncIpBansToVanilla();
        return $"Ban: ok (records={_config.Bans.Count})";
    }

    private static void Save()
    {
        BanYamlWriter.Save(_configPath, _config);
        _lastWrite = File.Exists(_configPath) ? File.GetLastWriteTimeUtc(_configPath) : DateTime.UtcNow;
    }

    private static void PruneExpired()
    {
        var now = DateTime.UtcNow;
        lock (Sync)
        {
            var removed = _config.Bans.RemoveAll(r => r.ExpiresAt.HasValue && r.ExpiresAt.Value <= now);
            if (removed > 0)
            {
                Save();
                SyncIpBansToVanilla();
            }
        }
    }

    private static void SyncIpBansToVanilla()
    {
        if (BaseServer.Instance == null)
            return;

        foreach (var ipText in _config.Bans.SelectMany(b => b.IpAddresses).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (TryParseIp(ipText, out var ip, out _))
                BaseServer.Instance.BanList.Add(ip!);
        }
    }

    private static void ApplyVanillaIpBan(IPAddress ip)
    {
        if (!BaseServer.Instance.BanList.Contains(ip))
            BaseServer.Instance.Ban(ip);
        else
            KickByIp(ip);
    }

    private static void RemoveVanillaIpBan(IPAddress ip)
    {
        BaseServer.Instance.BanList.Remove(ip);
    }

    private static void KickByIp(IPAddress ip)
    {
        foreach (var joined in PlayerServerService.JoinedPlayers.Values)
        {
            var peerIp = PlayerIpResolver.FromPeer(joined.Peer);
            if (peerIp != null && peerIp.Equals(ip))
                BaseServer.Instance.Kick(joined.Peer);
        }
    }

    private static void KickBySteamId(string steamId)
    {
        foreach (var joined in PlayerServerService.JoinedPlayers.Values)
        {
            var resolved = PlayerSteamResolver.Resolve(joined.Id, joined.Peer);
            if (resolved != null && SteamEquals(resolved, steamId))
                BaseServer.Instance.Kick(joined.Peer);
        }
    }

    private static bool TryParseIp(string text, out IPAddress? ip, out string? error)
    {
        ip = null;
        error = null;
        if (!IPAddress.TryParse(text.Trim(), out var parsed))
        {
            error = $"无效 IP: {text}";
            return false;
        }

        ip = parsed;
        return true;
    }

    private static bool IpEquals(string stored, IPAddress ip)
        => IPAddress.TryParse(stored, out var parsed) && parsed.Equals(ip);

    private static bool SteamEquals(string a, string b)
    {
        var na = PlayerSteamRegistry.NormalizeSteamId(a);
        var nb = PlayerSteamRegistry.NormalizeSteamId(b);
        return na != null && nb != null && na == nb;
    }

    private static bool NameEquals(string a, string b)
        => string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    private static string FormatReason(BanRecord record)
        => string.IsNullOrWhiteSpace(record.Reason) ? "封禁" : record.Reason!;
}
