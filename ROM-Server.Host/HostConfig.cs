namespace ROMServer.Host;

internal sealed class HostSettings
{
    public string ServerRoot { get; set; } = "";
    public bool FileLogEnabled { get; set; } = true;
    public int LogMaxMb { get; set; } = 50;

    /// <summary>指令回复、.say / say 等系统消息的统一发信人.</summary>
    public string ChatSenderName { get; set; } = "系统";
}

internal static class HostConfig
{
    private const int DefaultLogMaxMb = 50;

    private static string _configPath = "";
    private static HostSettings _settings = new();

    public static string ConfigPath => _configPath;
    public static string ServerRoot => _settings.ServerRoot;
    public static bool FileLogEnabled => _settings.FileLogEnabled;
    public static int LogMaxMb => _settings.LogMaxMb <= 0 ? DefaultLogMaxMb : _settings.LogMaxMb;

    public static string ChatSenderName =>
        string.IsNullOrWhiteSpace(_settings.ChatSenderName) ? "系统" : _settings.ChatSenderName.Trim();

    public static void Initialize(string detectedRoot)
    {
        detectedRoot = Path.GetFullPath(detectedRoot);
        _configPath = YamlConfig.EnsureYamlPath<HostSettings>(
            detectedRoot, ConfigFiles.Host, ConfigFiles.LegacyHost);
        var dirty = false;

        if (File.Exists(_configPath))
        {
            try
            {
                _settings = YamlConfig.Load<HostSettings>(_configPath) ?? new HostSettings();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ROM-Server] WARN: invalid {ConfigFiles.Host}, using defaults: {ex.Message}");
                _settings = new HostSettings();
                dirty = true;
            }
        }
        else
        {
            dirty = true;
        }

        if (string.IsNullOrWhiteSpace(_settings.ServerRoot))
        {
            _settings.ServerRoot = detectedRoot;
            dirty = true;
        }
        else
        {
            _settings.ServerRoot = Path.GetFullPath(_settings.ServerRoot);
        }

        if (_settings.LogMaxMb <= 0)
        {
            _settings.LogMaxMb = DefaultLogMaxMb;
            dirty = true;
        }

        if (string.IsNullOrWhiteSpace(_settings.ChatSenderName))
        {
            _settings.ChatSenderName = "系统";
            dirty = true;
        }

        ValidateServerRoot();

        if (dirty)
            HostYamlWriter.Save(_configPath, _settings);

        Console.WriteLine($"[ROM-Server] Config: {_configPath}");
    }

    public static string ForceReload()
    {
        if (string.IsNullOrEmpty(_configPath))
            return "Host: 未初始化";

        if (!File.Exists(_configPath))
            return "Host: 文件不存在";

        try
        {
            var previousRoot = _settings.ServerRoot;
            _settings = YamlConfig.Load<HostSettings>(_configPath) ?? new HostSettings();

            if (string.IsNullOrWhiteSpace(_settings.ServerRoot))
                _settings.ServerRoot = previousRoot;
            else
                _settings.ServerRoot = Path.GetFullPath(_settings.ServerRoot);

            if (_settings.LogMaxMb <= 0)
                _settings.LogMaxMb = DefaultLogMaxMb;

            if (string.IsNullOrWhiteSpace(_settings.ChatSenderName))
                _settings.ChatSenderName = "系统";

            if (!File.Exists(Path.Combine(_settings.ServerRoot, "Server.dll")))
            {
                _settings.ServerRoot = previousRoot;
                return $"Host: ok (chatSenderName={ChatSenderName}, serverRoot 无效已保留运行中路径)";
            }

            return $"Host: ok (chatSenderName={ChatSenderName}, logMaxMb={LogMaxMb})";
        }
        catch (Exception ex)
        {
            return $"Host: 失败 ({ex.Message})";
        }
    }

    private static void ValidateServerRoot()
    {
        if (!File.Exists(Path.Combine(_settings.ServerRoot, "Server.dll")))
        {
            throw new InvalidOperationException(
                $"Server.dll not found under serverRoot '{_settings.ServerRoot}'. " +
                $"Edit {ConfigFiles.Host} or place ROM-Server.Host next to Server.dll.");
        }
    }
}
