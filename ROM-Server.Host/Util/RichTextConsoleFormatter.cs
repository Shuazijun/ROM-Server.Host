using System.Text;

namespace ROMServer.Host.Util;

/// <summary>
/// 将游戏 RichText 标记剥离为纯文本, 供控制台与文件日志输出 (无 ANSI 转义).
/// 支持剥离: /c[#RRGGBB] /c[yellow] /cd /n, 以及 /f /i 等布局指令.
/// </summary>
internal static class RichTextConsoleFormatter
{
    public static string FormatForConsole(string text) => StripMarkup(text);

    public static string StripMarkup(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        if (!text.Contains('/'))
            return text;

        var sb = new StringBuilder(text.Length);
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == '/' && TryConsumeCommand(text, ref i, sb))
                continue;

            sb.Append(text[i]);
            i++;
        }

        return sb.ToString();
    }

    private static bool TryConsumeCommand(string text, ref int i, StringBuilder sb)
    {
        if (i + 1 >= text.Length)
            return false;

        var cmd = text[i + 1];

        if (cmd == 'n' && (i + 2 >= text.Length || text[i + 2] != '['))
        {
            sb.AppendLine();
            i += 2;
            return true;
        }

        if (i + 2 < text.Length && text.AsSpan(i, 3).SequenceEqual("/cd".AsSpan()))
        {
            i += 3;
            return true;
        }

        if ((cmd == 'f' || cmd == 't') && i + 2 < text.Length && text[i + 2] == 'd')
        {
            i += 3;
            return true;
        }

        if (cmd == 'c' && i + 2 < text.Length && text[i + 2] == '[')
        {
            var end = text.IndexOf(']', i + 3);
            if (end < 0)
                return false;

            i = end + 1;
            return true;
        }

        if (IsSkippableBracketCommand(cmd) && i + 2 < text.Length && text[i + 2] == '[')
        {
            var end = text.IndexOf(']', i + 3);
            if (end < 0)
                return false;

            i = end + 1;
            return true;
        }

        return false;
    }

    private static bool IsSkippableBracketCommand(char cmd)
        => cmd is 'f' or 'i' or 'e' or 's' or 'v' or 't';
}
