using System.Text;

namespace ROMServer.Host;

/// <summary>解析双引号边界参数, 支持转义与多行内容.</summary>
internal static class QuotedArgumentParser
{
    public static bool TryParseMessage(string? input, out string message, out string? error)
    {
        message = "";
        error = null;

        if (string.IsNullOrWhiteSpace(input))
        {
            error = "消息不能为空.";
            return false;
        }

        var text = input;
        if (!text.StartsWith('"'))
        {
            message = text;
            return true;
        }

        if (!TryReadQuotedString(text, 0, out var parsed, out var consumed))
        {
            error = "双引号未闭合.";
            return false;
        }

        var trailing = text[consumed..].Trim();
        if (trailing.Length > 0)
        {
            error = "公告消息应使用一对双引号包裹整段内容.";
            return false;
        }

        message = parsed;
        return true;
    }

    private static bool TryReadQuotedString(string text, int start, out string value, out int consumed)
    {
        value = "";
        consumed = 0;

        if (start >= text.Length || text[start] != '"')
            return false;

        var sb = new StringBuilder();
        var i = start + 1;

        while (i < text.Length)
        {
            var ch = text[i];
            if (ch == '\\' && i + 1 < text.Length)
            {
                var next = text[i + 1];
                if (next is '"' or '\\')
                {
                    sb.Append(next);
                    i += 2;
                    continue;
                }
            }

            if (ch == '"')
            {
                consumed = i + 1;
                value = sb.ToString();
                return true;
            }

            sb.Append(ch);
            i++;
        }

        return false;
    }
}
