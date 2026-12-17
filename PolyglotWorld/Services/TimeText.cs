namespace PolyglotWorld.Services;

public static class TimeText
{
    /// <summary>"just now", "5 min ago", "3 h ago", "2 d ago" or a date. Expects a UTC time.</summary>
    public static string Ago(DateTime utc)
    {
        var span = DateTime.UtcNow - utc;
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalDays < 1) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} d ago";
        return utc.ToLocalTime().ToString("dd MMM yyyy");
    }
}
