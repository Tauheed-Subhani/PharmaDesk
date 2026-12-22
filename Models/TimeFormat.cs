namespace PharmaDesk.Models;

// Shows a length of time in words, the same way everywhere
public static class TimeFormat
{
    // "just now", "5 min ago", "3 h ago", "2 d ago" (for a UTC time in the past)
    public static string Ago(DateTime utcTime)
    {
        var span = DateTime.UtcNow - utcTime;

        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return (int)span.TotalMinutes + " min ago";
        if (span.TotalDays < 1) return (int)span.TotalHours + " h ago";
        return (int)span.TotalDays + " d ago";
    }

    // 45 s, 12 min 5 s, 3 h 20 min, 2 d 4 h
    public static string Duration(TimeSpan span)
    {
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;

        if (span.TotalMinutes < 1) return (int)span.TotalSeconds + " s";
        if (span.TotalHours < 1) return span.Minutes + " min " + span.Seconds + " s";
        if (span.TotalDays < 1) return (int)span.TotalHours + " h " + span.Minutes + " min";
        return (int)span.TotalDays + " d " + span.Hours + " h";
    }

    // How long something has been waiting, in short words: "12 min", "3 h 5 min", "2 days"
    public static string Wait(DateTime utcTime)
    {
        var wait = DateTime.UtcNow - utcTime;

        if (wait.TotalMinutes < 1) return "under 1 min";
        if (wait.TotalHours < 1) return (int)wait.TotalMinutes + " min";
        if (wait.TotalDays < 1) return (int)wait.TotalHours + " h " + wait.Minutes + " min";
        return (int)wait.TotalDays + ((int)wait.TotalDays == 1 ? " day" : " days");
    }
}
