namespace LaptopInspector.Core.Services.Formatting;

/// <summary>Shared, culture-invariant humanisation helpers reused by UI and reports.</summary>
public static class HumanReadable
{
    private static readonly string[] SizeUnits = ["B", "KB", "MB", "GB", "TB", "PB"];

    /// <summary>Formats a byte count as a binary-prefixed size, e.g. "931.5 GB".</summary>
    public static string Bytes(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < SizeUnits.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        return $"{size:0.#} {SizeUnits[unit]}";
    }

    /// <summary>Formats milliwatt-hours as watt-hours, e.g. "52,300 mWh" → "52.3 Wh".</summary>
    public static string MilliwattHours(long mwh) => $"{mwh / 1000.0:0.#} Wh";

    /// <summary>Formats a duration compactly, e.g. "3d 4h 12m".</summary>
    public static string Duration(TimeSpan span)
    {
        if (span <= TimeSpan.Zero)
        {
            return "—";
        }

        var parts = new List<string>();
        if (span.Days > 0) parts.Add($"{span.Days}d");
        if (span.Hours > 0) parts.Add($"{span.Hours}h");
        if (span.Minutes > 0 && span.Days == 0) parts.Add($"{span.Minutes}m");
        return parts.Count > 0 ? string.Join(" ", parts) : "<1m";
    }
}
