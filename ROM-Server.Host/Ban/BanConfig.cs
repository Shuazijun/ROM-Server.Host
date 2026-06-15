namespace ROMServer.Host;

internal sealed class BanRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public List<string> PlayerNames { get; set; } = new();
    public List<string> IpAddresses { get; set; } = new();
    public List<string> SteamIds { get; set; } = new();
    public string? Reason { get; set; }
    public DateTime BannedAt { get; set; } = DateTime.UtcNow;
    public string? BannedBy { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

internal sealed class BanlistConfig
{
    public List<BanRecord> Bans { get; set; } = new();
}
