namespace ROMServer.Host;

internal enum PermissionLevel
{
    Player = 0,
    Moderator = 1,
    Admin = 2,
    SuperAdmin = 3
}

internal static class PermissionNames
{
    public const string Player = "player";
    public const string Moderator = "moderator";
    public const string Admin = "admin";
    public const string SuperAdmin = "superadmin";

    public static PermissionLevel Parse(string? role)
    {
        return role?.Trim().ToLowerInvariant() switch
        {
            Moderator or "mod" => PermissionLevel.Moderator,
            Admin => PermissionLevel.Admin,
            SuperAdmin or "super" or "superadmin" => PermissionLevel.SuperAdmin,
            _ => PermissionLevel.Player
        };
    }

    public static bool TryParseRoleAlias(string? role, out PermissionLevel level)
    {
        level = Parse(role);
        return level > PermissionLevel.Player;
    }

    public static string ToRoleName(PermissionLevel level) => level switch
    {
        PermissionLevel.Moderator => Moderator,
        PermissionLevel.Admin => Admin,
        PermissionLevel.SuperAdmin => SuperAdmin,
        _ => Player
    };
}
