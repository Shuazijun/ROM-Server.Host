namespace ROMServer.Host;

internal sealed class AuthKeyEntry
{
    public string Role { get; set; } = PermissionNames.Admin;
    public string Phrase { get; set; } = "";
    /// <summary>可选备注, 仅用于控制台区分同名角色多条密钥.</summary>
    public string? Label { get; set; }
}
