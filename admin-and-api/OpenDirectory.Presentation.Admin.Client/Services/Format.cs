using System.Globalization;
using MudBlazor;
using OpenDirectory.Domain.Enums;

namespace OpenDirectory.Presentation.Admin.Client.Services;

/// <summary>Display helpers shared by the pages.</summary>
public static class Format
{
    // Timestamps come from the server as UTC (the JSON has no offset for DB values).
    public static string Stamp(DateTime? value) =>
        value is null ? "—" : ToLocal(value.Value).ToString("d MMM yyyy, HH:mm", CultureInfo.CurrentCulture);

    public static string Day(DateTime? value) =>
        value is null ? "—" : ToLocal(value.Value).ToString("d MMM yyyy", CultureInfo.CurrentCulture);

    public static string Relative(DateTime? value)
    {
        if (value is null) return "Never";
        var span = DateTime.UtcNow - AsUtc(value.Value);
        if (span.TotalMinutes < 1) return "just now";
        if (span.TotalHours < 1) return $"{(int)span.TotalMinutes} min ago";
        if (span.TotalDays < 1) return $"{(int)span.TotalHours} h ago";
        if (span.TotalDays < 30) return $"{(int)span.TotalDays} d ago";
        return Day(value);
    }

    public static string Number(int value) => value.ToString("N0", CultureInfo.CurrentCulture);

    public static string Rating(double value) => value.ToString("0.0", CultureInfo.CurrentCulture);

    /// <summary>Percentage change versus the previous period; null when there is nothing to compare with.</summary>
    public static double? Delta(int current, int previous) =>
        previous == 0 ? null : (current - previous) * 100d / previous;

    public static DateTime AsUtc(DateTime value) => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime ToLocal(DateTime value) => AsUtc(value).ToLocalTime();

    public static Color StatusColor(string status) => status switch
    {
        nameof(BusinessStatus.Approved) => Color.Success,
        nameof(VerificationStatus.Verified) => Color.Success,
        nameof(BusinessStatus.Pending) => Color.Warning,
        nameof(BusinessStatus.Rejected) => Color.Error,
        nameof(BusinessStatus.Disabled) => Color.Default,
        _ => Color.Default
    };

    public static string Truncate(string? value, int max) =>
        string.IsNullOrEmpty(value) || value.Length <= max ? value ?? string.Empty : value[..max] + "…";
}
