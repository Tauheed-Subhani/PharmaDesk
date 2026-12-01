namespace PharmaDesk.Models;

// Shows a length of time in words, the same way everywhere
public static class TimeFormat
{
    // 45 s, 12 min 5 s, 3 h 20 min, 2 d 4 h
    public static string Duration(TimeSpan span)
    {
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;

        if (span.TotalMinutes < 1) return (int)span.TotalSeconds + " s";
        if (span.TotalHours < 1) return span.Minutes + " min " + span.Seconds + " s";
        if (span.TotalDays < 1) return (int)span.TotalHours + " h " + span.Minutes + " min";
        return (int)span.TotalDays + " d " + span.Hours + " h";
    }
}
