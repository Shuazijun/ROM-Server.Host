using CandideServer.MessageModels;
using CandideServer.Models;
using CandideServer.ServerServices;

namespace ROMServer.Host;

internal sealed class BroadcastMessageEntry
{
    public string? Text { get; set; }
    public List<string>? Lines { get; set; }
}

internal sealed class BroadcastConfig
{
    public bool Enabled { get; set; }
    public int IntervalSeconds { get; set; } = 300;
    public string Sender { get; set; } = "公告";
    public string MessageType { get; set; } = "WorldEvent";
    public bool Silent { get; set; } = true;
    public List<BroadcastMessageEntry>? Messages { get; set; }
}

/// <summary>定时全服公告, 配置 ROM-Server.Broadcast.yaml, 支持 RichText 与多条轮播.</summary>
internal static class BroadcastService
{
    private const int MinIntervalSeconds = 30;

    private static readonly object Sync = new();
    private static string _configPath = "";
    private static DateTime _lastWrite = DateTime.MinValue;
    private static DateTime _lastSentUtc = DateTime.MinValue;
    private static int _messageIndex;
    private static BroadcastConfig _config = new();

    public static void Initialize(string serverRoot)
    {
        _configPath = Path.Combine(serverRoot, ConfigFiles.Broadcast);
        if (!File.Exists(_configPath))
            BroadcastYamlWriter.Save(_configPath, CreateDefaultConfig());

        Reload(force: true);
        _lastSentUtc = DateTime.UtcNow;
        Console.WriteLine(
            $"[ROM-Server] Broadcast: enabled={_config.Enabled}, interval={_config.IntervalSeconds}s, " +
            $"messages={_config.Messages?.Count ?? 0}, config={_configPath}");
    }

    public static void Tick()
    {
        Reload(force: false);
        if (!_config.Enabled)
            return;

        var messages = _config.Messages;
        if (messages == null || messages.Count == 0)
            return;

        var interval = TimeSpan.FromSeconds(Math.Max(MinIntervalSeconds, _config.IntervalSeconds));
        if (DateTime.UtcNow - _lastSentUtc < interval)
            return;

        var index = _messageIndex;
        var body = BuildBody(messages[index]);
        _messageIndex = (_messageIndex + 1) % messages.Count;
        if (string.IsNullOrWhiteSpace(body))
            return;

        _lastSentUtc = DateTime.UtcNow;

        ChatLogServerService.SendChatLogMessage(new ChatLogMessage
        {
            Text = body,
            MessageType = ParseMessageType(_config.MessageType),
            Sender = string.IsNullOrWhiteSpace(_config.Sender) ? "公告" : _config.Sender,
            Silent = _config.Silent
        });

        Console.WriteLine($"[ROM-Server] Broadcast sent message {index + 1}/{messages.Count}, sender={_config.Sender}");
    }

    private static string BuildBody(BroadcastMessageEntry entry)
    {
        string? raw;
        if (entry.Lines is { Count: > 0 })
            raw = string.Join("/n", entry.Lines);
        else
            raw = entry.Text;

        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var online = PlayerServerService.JoinedPlayers.Count.ToString();
        return raw.Replace("{online}", online, StringComparison.OrdinalIgnoreCase);
    }

    private static ChatMessageType ParseMessageType(string? value) => value?.Trim() switch
    {
        "Normal" => ChatMessageType.Normal,
        "DeveloperInfo" => ChatMessageType.DeveloperInfo,
        "DeveloperError" => ChatMessageType.DeveloperError,
        "BadWorldEvent" => ChatMessageType.BadWorldEvent,
        _ => ChatMessageType.WorldEvent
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
                var wasEnabled = _config.Enabled;
                _config = YamlConfig.Load<BroadcastConfig>(_configPath) ?? new BroadcastConfig();
                _lastWrite = write;
                if (_messageIndex >= (_config.Messages?.Count ?? 0))
                    _messageIndex = 0;

                if (_config.Enabled && (!wasEnabled || force))
                    _lastSentUtc = DateTime.MinValue;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROM-Server] WARN: failed to reload {ConfigFiles.Broadcast}: {ex.Message}");
            }
        }
    }

    public static string ForceReload()
    {
        if (!File.Exists(_configPath))
            return "Broadcast: 文件不存在";

        Reload(force: true);
        var count = _config.Messages?.Count ?? 0;
        var next = _config.Enabled && count > 0 ? "下帧可发送" : "未启用或无消息";
        return $"Broadcast: enabled={_config.Enabled}, interval={_config.IntervalSeconds}s, messages={count}, {next}";
    }

    private static BroadcastConfig CreateDefaultConfig() => new()
    {
        Enabled = false,
        IntervalSeconds = 300,
        Sender = "公告",
        MessageType = "WorldEvent",
        Silent = true,
        Messages =
        [
            new BroadcastMessageEntry
            {
                Lines =
                [
                    "/c[#FFD700]欢迎来到服务器!/cd",
                    "/n/c[#FFFFFF]输入 .help 查看指令, 当前在线 {online} 人./cd"
                ]
            },
            new BroadcastMessageEntry
            {
                Text = "/c[#88FF88]祝游戏愉快!/cd"
            }
        ]
    };
}
