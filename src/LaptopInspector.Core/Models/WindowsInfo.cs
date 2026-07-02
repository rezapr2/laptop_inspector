namespace LaptopInspector.Core.Models;

/// <summary>Operating-system edition, build and activation state.</summary>
public sealed class WindowsInfo
{
    public string Edition { get; init; } = "Unknown";
    public string Version { get; init; } = "Unknown";
    public string Build { get; init; } = "Unknown";
    public string Architecture { get; init; } = "Unknown";
    public DateTimeOffset? InstallDate { get; init; }
    public TimeSpan Uptime { get; init; }
    public ActivationStatus Activation { get; init; } = ActivationStatus.Unknown;
}

/// <summary>Windows licensing state as reported by SoftwareLicensingProduct.</summary>
public enum ActivationStatus
{
    Unknown = 0,
    Unlicensed,
    Licensed,
    OutOfBox,
    OutOfTolerance,
    Notification,
}
