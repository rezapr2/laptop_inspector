using System.Globalization;
using System.Management;
using System.Runtime.Versioning;

namespace LaptopInspector.Core.Services.Wmi;

/// <summary>
/// Thin, defensive wrapper around <see cref="ManagementObjectSearcher"/>.
/// Centralises query execution and null-safe property extraction so the
/// individual services stay readable and never crash on a missing field.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class WmiHelper
{
    /// <summary>Runs a WQL query in the given namespace and returns the results.</summary>
    public static IEnumerable<ManagementBaseObject> Query(
        string query,
        string scope = @"root\CIMV2")
    {
        using var searcher = new ManagementObjectSearcher(scope, query);
        // Materialise into a list so callers can enumerate after the searcher is
        // disposed. The collection itself is intentionally not disposed here: doing
        // so can release the underlying objects the caller still needs to read.
        return searcher.Get().Cast<ManagementBaseObject>().ToList();
    }

    public static string GetString(this ManagementBaseObject obj, string property, string fallback = "Unknown")
    {
        try
        {
            var value = obj[property];
            var text = value?.ToString()?.Trim();
            return string.IsNullOrEmpty(text) ? fallback : text;
        }
        catch
        {
            return fallback;
        }
    }

    public static long GetLong(this ManagementBaseObject obj, string property, long fallback = 0)
    {
        try
        {
            var value = obj[property];
            return value is null
                ? fallback
                : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return fallback;
        }
    }

    public static int GetInt(this ManagementBaseObject obj, string property, int fallback = 0)
        => (int)obj.GetLong(property, fallback);

    public static bool? GetBool(this ManagementBaseObject obj, string property)
    {
        try
        {
            var value = obj[property];
            return value is null ? null : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Parses a CIM DATETIME string (yyyyMMddHHmmss.ffffff±UUU).</summary>
    public static DateTimeOffset? GetDateTime(this ManagementBaseObject obj, string property)
    {
        try
        {
            var raw = obj[property]?.ToString();
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            return ManagementDateTimeConverter.ToDateTime(raw);
        }
        catch
        {
            return null;
        }
    }
}
