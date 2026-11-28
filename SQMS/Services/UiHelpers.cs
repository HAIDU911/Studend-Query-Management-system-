using SQMS.Models;

namespace SQMS.Services;

/// <summary>Small presentation helpers shared by the views, controllers and API.</summary>
public static class UiHelpers
{
    public static string Reference(int id, DateTime createdOn) => $"Q-{createdOn.Year}-{id:D4}";

    public static string Label(this QueryStatus status) => status switch
    {
        QueryStatus.InProgress => "In Progress",
        _ => status.ToString()
    };

    public static string StatusClass(this QueryStatus status) => status switch
    {
        QueryStatus.Submitted => "bg-status-submitted-bg text-status-submitted-fg",
        QueryStatus.Assigned => "bg-status-assigned-bg text-status-assigned-fg",
        QueryStatus.InProgress => "bg-status-progress-bg text-status-progress-fg",
        QueryStatus.Resolved => "bg-status-resolved-bg text-status-resolved-fg",
        _ => "bg-status-closed-bg text-status-closed-fg"
    };

    public static string PriorityClass(this QueryPriority priority) => priority switch
    {
        QueryPriority.High => "bg-priority-high text-on-priority-high",
        QueryPriority.Medium => "bg-priority-medium-bg text-priority-medium-fg",
        _ => "bg-priority-low-bg text-priority-low-fg"
    };

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "?";
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0][..1].ToUpperInvariant()
            : (parts[0][..1] + parts[^1][..1]).ToUpperInvariant();
    }

    private static readonly TimeZoneInfo DisplayZone = ResolveZone();

    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "Asia/Karachi", "Pakistan Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Local;
    }

    /// <summary>Dates are stored in UTC and shown as "26 Nov 2026, 14:05" in university time.</summary>
    public static string FormatDate(DateTime utc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), DisplayZone);
        return local.ToString("dd MMM yyyy, HH:mm");
    }

    public static string Relative(DateTime utc)
    {
        var span = DateTime.UtcNow - DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalMinutes < 60) return Plural((int)span.TotalMinutes, "minute");
        if (span.TotalHours < 24) return Plural((int)span.TotalHours, "hour");
        if (span.TotalDays < 30) return Plural((int)span.TotalDays, "day");
        return Plural((int)(span.TotalDays / 30), "month");
    }

    private static string Plural(int n, string unit) => $"{n} {unit}{(n == 1 ? "" : "s")} ago";

    /// <summary>
    /// Parses "In Progress", "InProgress" or "in progress". Numbers are rejected on purpose,
    /// so the API accepts only the five real status names.
    /// </summary>
    public static bool TryParseStatus(string? text, out QueryStatus status)
    {
        status = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var normalized = text.Replace(" ", string.Empty);
        foreach (var name in Enum.GetNames<QueryStatus>())
        {
            if (string.Equals(name, normalized, StringComparison.OrdinalIgnoreCase))
            {
                status = Enum.Parse<QueryStatus>(name);
                return true;
            }
        }
        return false;
    }
}
