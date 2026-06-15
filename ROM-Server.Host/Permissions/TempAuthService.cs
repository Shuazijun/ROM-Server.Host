using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace ROMServer.Host;

/// <summary>断线失效的临时管理权限 (.auth 认证, 不写回配置文件).</summary>
internal static class TempAuthService
{
    private static readonly ConcurrentDictionary<int, PermissionLevel> ByPlayerId = new();

    public static bool TryGetLevel(int playerId, out PermissionLevel level)
        => ByPlayerId.TryGetValue(playerId, out level);

    public static bool IsAuthenticated(int playerId) => ByPlayerId.ContainsKey(playerId);

    public static bool TryAuthenticate(
        int playerId,
        string? roleArg,
        string phrase,
        IReadOnlyList<AuthKeyEntry> keys,
        out PermissionLevel granted,
        out string? error)
    {
        granted = PermissionLevel.Player;

        if (keys.Count == 0)
        {
            error = "服务器未配置 authKeys, 请联系服主.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(phrase))
        {
            error = string.IsNullOrWhiteSpace(roleArg)
                ? "用法: .auth <角色> <密钥>  例: .auth mod <key>"
                : $"用法: .auth {roleArg} <密钥>";
            return false;
        }

        phrase = phrase.Trim();
        var candidates = keys
            .Where(k => AuthPhraseHelper.IsValid(k.Phrase) && FixedTimeEquals(phrase, k.Phrase.Trim()))
            .ToList();

        if (!string.IsNullOrWhiteSpace(roleArg))
        {
            if (!PermissionNames.TryParseRoleAlias(roleArg, out var want))
            {
                error = $"未知角色: {roleArg} (可用: mod, moderator, admin, superadmin)";
                return false;
            }

            candidates = candidates.Where(k => PermissionNames.Parse(k.Role) == want).ToList();
        }

        if (candidates.Count == 0)
        {
            error = "认证失败, 角色或密钥不正确.";
            return false;
        }

        if (candidates.Count > 1 && string.IsNullOrWhiteSpace(roleArg))
        {
            error = "密钥存在冲突, 请使用 .auth <角色> <密钥>";
            return false;
        }

        granted = PermissionNames.Parse(candidates[0].Role);
        ByPlayerId[playerId] = granted;
        error = null;
        return true;
    }

    public static void Revoke(int playerId) => ByPlayerId.TryRemove(playerId, out _);

    private static bool FixedTimeEquals(string a, string b)
    {
        var ba = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return ba.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ba, bb);
    }
}
