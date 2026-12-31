using System.Text.RegularExpressions;

namespace SmartDoor.Web.Services;

public static class VietnamTime
{
    private static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateTime ToVietnam(DateTime utc)
    {
        var normalized = utc.Kind == DateTimeKind.Utc ? utc : DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return normalized.Add(Offset);
    }

    public static DateTime FromVietnamToUtc(DateTime localVn)
    {
        var unspecified = DateTime.SpecifyKind(localVn, DateTimeKind.Unspecified);
        return DateTime.SpecifyKind(unspecified.Subtract(Offset), DateTimeKind.Utc);
    }

    public static string Format(DateTime? utc, string format = "dd/MM/yyyy HH:mm:ss")
    {
        if (!utc.HasValue) return "Chưa có dữ liệu";
        return ToVietnam(utc.Value).ToString(format);
    }
}

public static class RfidUidHelper
{
    private static readonly Regex HexRegex = new("^[0-9A-F]+$", RegexOptions.Compiled);

    public static string Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return raw.Trim()
            .Replace(" ", "")
            .Replace(":", "")
            .Replace("-", "")
            .ToUpperInvariant();
    }

    public static bool IsValid(string? raw, out string normalized, out string error)
    {
        normalized = Normalize(raw);
        if (string.IsNullOrEmpty(normalized))
        {
            error = "Vui lòng nhập UID thẻ RFID.";
            return false;
        }

        if (!HexRegex.IsMatch(normalized))
        {
            error = "UID chỉ được chứa ký tự hex (0-9, A-F).";
            return false;
        }

        // Hỗ trợ 4 byte (8 hex), 7 byte (14 hex), 10 byte (20 hex)
        if (normalized.Length != 8 && normalized.Length != 14 && normalized.Length != 20)
        {
            error = "UID phải có độ dài 4 byte (8 ký tự), 7 byte (14 ký tự) hoặc 10 byte (20 ký tự hex).";
            return false;
        }

        error = string.Empty;
        return true;
    }
}

public static class CsvHelper
{
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        // Ngăn CSV injection
        if (value.StartsWith('=') || value.StartsWith('+') || value.StartsWith('-') || value.StartsWith('@') || value.StartsWith('\t') || value.StartsWith('\r'))
        {
            value = "'" + value;
        }
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }
}

