namespace LaptopInspector.Core.Models;

/// <summary>Configuration-Manager state for a PnP device (Device Manager health).</summary>
public sealed class DeviceHealthEntry
{
    public string Name { get; init; } = "Unknown";
    public string DeviceClass { get; init; } = "Unknown";
    public string Status { get; init; } = "Unknown";

    /// <summary>Win32 ConfigManagerErrorCode (0 = working properly).</summary>
    public int ErrorCode { get; init; }

    public bool HasProblem => ErrorCode != 0;
    public string ProblemDescription { get; init; } = string.Empty;
}
