namespace LaptopInspector.Core.Models;

/// <summary>Firmware / platform-security information.</summary>
public sealed class BiosInfo
{
    public string Manufacturer { get; init; } = "Unknown";
    public string Version { get; init; } = "Unknown";
    public DateTimeOffset? ReleaseDate { get; init; }
    public bool? SecureBootEnabled { get; init; }
    public string TpmVersion { get; init; } = "Unknown";
    public bool? VirtualizationEnabled { get; init; }
}
