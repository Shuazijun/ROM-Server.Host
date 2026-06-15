namespace ROMServer.Host;

internal sealed record PlayerIdentity(
    string Name,
    int PlayerId,
    string? SteamId)
{
    public bool HasSteamId => !string.IsNullOrEmpty(SteamId);
}
