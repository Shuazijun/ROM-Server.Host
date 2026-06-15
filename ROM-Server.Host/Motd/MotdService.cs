using CandideServer.EventBus;
using CandideServer.MessageModels;
using CandideServer.Models;
using CandideServer.Server.Network;
using CandideServer.ServerServices;

namespace ROMServer.Host;

internal sealed class MotdConfig
{
    public bool Enabled { get; set; } = true;
    public string Sender { get; set; } = ChatSender.System;
    public string MessageType { get; set; } = "DeveloperInfo";
    public bool Silent { get; set; } = true;
    public string? Text { get; set; }
    public List<string>? Lines { get; set; }
}

/// <summary>进服 MOTD: 仅对登录玩家单播(SendHostMessage -> peer)</summary>
internal static class MotdService
{
    private static readonly object Sync = new();
    private static string _configPath = "";
    private static DateTime _lastWrite = DateTime.MinValue;
    private static MotdConfig _config = new();

    public static void Initialize(string serverRoot)
    {
        _configPath = YamlConfig.EnsureYamlPath<MotdConfig>(
            serverRoot, ConfigFiles.Motd, ConfigFiles.LegacyMotd);
        Reload(force: true);
        Console.WriteLine($"[ROM-Server] MOTD: enabled={_config.Enabled}, config={_configPath}");
    }

    public static void SendToPlayer(EventBusArgs args, ServerJoinedPlayerModel joined)
    {
        Reload(force: false);
        if (!_config.Enabled)
            return;

        var body = BuildBody(joined);
        if (string.IsNullOrWhiteSpace(body))
            return;

        var msg = new ChatLogMessage
        {
            Text = body,
            MessageType = ParseMessageType(_config.MessageType),
            Sender = _config.Sender,
            Silent = _config.Silent
        };

        ChatLogServerService.SendChatLogMessage(msg, args.Peer);
        Console.WriteLine($"[ROM-Server] MOTD sent to {joined.CharacterModel.Character.Name} (peer {args.Peer.Id})");
    }

    private static string BuildBody(ServerJoinedPlayerModel joined)
    {
        string? raw;
        if (_config.Lines is { Count: > 0 })
            raw = string.Join("/n", _config.Lines);
        else
            raw = _config.Text;

        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var name = joined.CharacterModel.Character.Name;
        var online = PlayerServerService.JoinedPlayers.Count.ToString();

        return raw
            .Replace("{player}", name, StringComparison.OrdinalIgnoreCase)
            .Replace("{online}", online, StringComparison.OrdinalIgnoreCase);
    }

    private static ChatMessageType ParseMessageType(string? value) => value?.Trim() switch
    {
        "Normal" => ChatMessageType.Normal,
        "WorldEvent" => ChatMessageType.WorldEvent,
        "DeveloperError" => ChatMessageType.DeveloperError,
        "BadWorldEvent" => ChatMessageType.BadWorldEvent,
        _ => ChatMessageType.DeveloperInfo
    };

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
                _config = YamlConfig.Load<MotdConfig>(_configPath) ?? new MotdConfig();
                _lastWrite = write;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROM-Server] WARN: failed to reload {ConfigFiles.Motd}: {ex.Message}");
            }
        }
    }

    public static string ForceReload()
    {
        Reload(force: true);
        return $"MOTD: enabled={_config.Enabled}, sender={_config.Sender}";
    }
}
