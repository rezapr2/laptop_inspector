namespace LaptopInspector.Core.Models;

/// <summary>A network interface (Ethernet / Wi-Fi) and its live status.</summary>
public sealed class NetworkAdapterInfo
{
    public string Name { get; init; } = "Unknown";
    public string Description { get; init; } = "Unknown";
    public NetworkAdapterType Type { get; init; } = NetworkAdapterType.Unknown;
    public string MacAddress { get; init; } = "Unknown";
    public string IpAddress { get; init; } = "Unknown";
    public string DriverVersion { get; init; } = "Unknown";
    public bool IsConnected { get; init; }

    /// <summary>Wi-Fi signal quality as a percentage (null for wired).</summary>
    public int? SignalQualityPercent { get; init; }
    public long LinkSpeedBitsPerSecond { get; init; }
}

public enum NetworkAdapterType
{
    Unknown = 0,
    Ethernet,
    WiFi,
    Bluetooth,
    Loopback,
    Virtual,
}
