using System.Text;
using CandideServer.Server.Network;
using CandideServer.ServerServices;

namespace ROMServer.Host.Util;

/// <summary>将 Console.Out / Console.Error 同时写入 Logs 目录下的启动时间日志文件.</summary>
internal static class ServerFileLog
{
    private const long DefaultMaxBytes = 50L * 1024 * 1024;

    private static LogFileState? _state;
    private static TextWriter? _originalOut;
    private static TextWriter? _originalErr;
    private static string _logPath = "";

    public static string LogPath => _logPath;
    public static bool IsLimitReached => _state?.LimitReached ?? false;
    public static long MaxBytes => _state?.MaxBytes ?? DefaultMaxBytes;

    public static void Install(string serverRoot)
    {
        if (!HostConfig.FileLogEnabled)
            return;

        var logsDir = Path.Combine(serverRoot, "Logs");
        Directory.CreateDirectory(logsDir);

        var startedAt = LocalTime.Now;
        _logPath = Path.Combine(logsDir, $"{startedAt:yyyy-MM-dd_HH-mm-ss}.log");

        var fileStream = new FileStream(_logPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read);
        var fileWriter = new StreamWriter(fileStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false))
        {
            AutoFlush = true
        };

        _originalOut = Console.Out;
        _originalErr = Console.Error;

        var maxBytes = HostConfig.LogMaxMb * 1024L * 1024L;
        _state = new LogFileState(fileStream, fileWriter, maxBytes, OnLogLimitReached);
        WriteHeader(fileWriter, startedAt, serverRoot);

        Console.SetOut(new TeeTextWriter(_originalOut, _state));
        Console.SetError(new TeeTextWriter(_originalErr, _state));

        AppDomain.CurrentDomain.ProcessExit += (_, _) => Shutdown();
        Console.CancelKeyPress += (_, _) => Shutdown();

        Console.WriteLine($"[ROM-Server] Log file: {_logPath} (max {MaxBytes / 1024 / 1024} MB)");
    }

    public static void NotifyAdminOnJoin(ConnectedPeer peer, ServerJoinedPlayerModel joined, string? steamId)
    {
        if (!IsLimitReached)
            return;

        var identity = new PlayerIdentity(
            joined.CharacterModel.Character.Name,
            joined.Id,
            steamId);

        if (!PermissionService.HasLevel(identity, PermissionLevel.Moderator))
            return;

        var fileName = Path.GetFileName(_logPath);
        var limitMb = MaxBytes / 1024 / 1024;
        ChatReply.ToPeer(peer,
            "/c[#FF2222][! 日志告警 !]/cd " +
            $"/c[#FF6600]当前会话日志已超过 {limitMb}MB, 已停止写入文件./cd" +
            "/n/c[#FFCC00]文件: /cd" + $"/c[#FFFFFF]{fileName}/cd" +
            "/n/c[#88FF88]请清理 Logs/ 目录或归档旧日志后重启服务器./cd");
    }

    private static void OnLogLimitReached()
    {
        _originalOut?.WriteLine(
            $"[ROM-Server] WARN: Log file reached {MaxBytes / 1024 / 1024} MB; file logging stopped for this session.");
    }

    private static void WriteHeader(StreamWriter writer, DateTime startedAt, string serverRoot)
    {
        writer.WriteLine($"# ROM-Server.Host session started {LocalTime.FormatLog(startedAt)}");
        writer.WriteLine($"# Root: {serverRoot}");
        writer.WriteLine($"# TZ: {TimeZoneInfo.Local.Id} ({LocalTime.GetTzAbbrev()})");
        writer.WriteLine($"# Max log size: {MaxBytes / 1024 / 1024} MB");
        writer.WriteLine();
    }

    private static void Shutdown()
    {
        if (_state?.Writer is null)
            return;

        try
        {
            if (!_state.LimitReached)
            {
                _state.Writer.WriteLine();
                _state.Writer.WriteLine($"# Session ended {LocalTime.FormatLog(LocalTime.Now)}");
            }

            _state.Writer.Flush();
            _state.Writer.Dispose();
            _state.Stream.Dispose();
        }
        catch
        {
            // Best effort on shutdown.
        }
        finally
        {
            _state = null;
        }
    }
}

internal sealed class LogFileState
{
    private readonly Action? _onLimitReached;

    public FileStream Stream { get; }
    public StreamWriter Writer { get; }
    public long MaxBytes { get; }
    public bool LimitReached { get; private set; }

    public LogFileState(FileStream stream, StreamWriter writer, long maxBytes, Action? onLimitReached)
    {
        Stream = stream;
        Writer = writer;
        MaxBytes = maxBytes;
        _onLimitReached = onLimitReached;
    }

    public void CheckLimit()
    {
        if (LimitReached || Stream.Length < MaxBytes)
            return;

        LimitReached = true;

        try
        {
            Writer.WriteLine();
            Writer.WriteLine(
                $"# Log stopped: reached {MaxBytes / 1024 / 1024} MB limit at {LocalTime.FormatLog(LocalTime.Now)}");
            Writer.Flush();
        }
        catch
        {
            // Ignore errors while closing out the log file.
        }

        _onLimitReached?.Invoke();
    }
}

internal sealed class TeeTextWriter : TextWriter
{
    private readonly TextWriter _primary;
    private readonly LogFileState _state;
    private readonly object _sync = new();

    public TeeTextWriter(TextWriter primary, LogFileState state)
    {
        _primary = primary;
        _state = state;
    }

    public override Encoding Encoding => _primary.Encoding;

    public override void Write(char value)
    {
        lock (_sync)
        {
            _primary.Write(value);
            WriteSecondary(w => w.Write(value));
        }
    }

    public override void Write(char[] buffer, int index, int count)
    {
        lock (_sync)
        {
            _primary.Write(buffer, index, count);
            WriteSecondary(w => w.Write(buffer, index, count));
        }
    }

    public override void Write(string? value)
    {
        lock (_sync)
        {
            _primary.Write(value);
            WriteSecondary(w => w.Write(value));
        }
    }

    public override void WriteLine(string? value)
    {
        lock (_sync)
        {
            _primary.WriteLine(value);
            WriteSecondary(w => w.WriteLine(value));
        }
    }

    public override void Flush()
    {
        lock (_sync)
        {
            _primary.Flush();
            if (!_state.LimitReached)
            {
                _state.Writer.Flush();
                _state.CheckLimit();
            }
        }
    }

    private void WriteSecondary(Action<StreamWriter> write)
    {
        if (_state.LimitReached)
            return;

        write(_state.Writer);
        _state.CheckLimit();
    }
}
