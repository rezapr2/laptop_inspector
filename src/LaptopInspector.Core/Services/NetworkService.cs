using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.Versioning;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Wmi;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Services;

/// <summary>
/// Enumerates network adapters using <see cref="NetworkInterface"/>, enriches
/// Wi-Fi entries with live signal strength via <c>netsh wlan</c>, and pulls
/// driver versions from WMI.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class NetworkService : INetworkService
{
    private readonly ILogger<NetworkService> _logger;

    public NetworkService(ILogger<NetworkService> logger) => _logger = logger;

    public Task<IReadOnlyList<NetworkAdapterInfo>> GetAdaptersAsync(
        CancellationToken cancellationToken = default)
        => Task.Run(() => ReadAdapters(), cancellationToken);

    private IReadOnlyList<NetworkAdapterInfo> ReadAdapters()
    {
        var driverVersions = ReadDriverVersions();
        var wifiSignal = ReadWifiSignalPercent();
        var adapters = new List<NetworkAdapterInfo>();

        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
            {
                continue;
            }

            var type = MapType(nic.NetworkInterfaceType);
            var ip = nic.GetIPProperties().UnicastAddresses
                .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?
                .Address.ToString() ?? "—";

            var isWifi = type == NetworkAdapterType.WiFi;
            adapters.Add(new NetworkAdapterInfo
            {
                Name = nic.Name,
                Description = nic.Description,
                Type = type,
                MacAddress = FormatMac(nic.GetPhysicalAddress()),
                IpAddress = ip,
                IsConnected = nic.OperationalStatus == OperationalStatus.Up,
                LinkSpeedBitsPerSecond = nic.Speed,
                SignalQualityPercent = isWifi ? wifiSignal : null,
                DriverVersion = driverVersions.GetValueOrDefault(nic.Description, "Unknown"),
            });
        }

        return adapters;
    }

    public async Task<bool> HasInternetAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync("8.8.8.8", 2000).ConfigureAwait(false);
            return reply.Status == IPStatus.Success;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Internet connectivity check failed.");
            return false;
        }
    }

    private Dictionary<string, string> ReadDriverVersions()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var d in WmiHelper.Query(
                "SELECT DeviceName, DriverVersion FROM Win32_PnPSignedDriver WHERE DeviceClass = 'NET'"))
            {
                var name = d.GetString("DeviceName", string.Empty);
                if (!string.IsNullOrEmpty(name))
                {
                    map[name] = d.GetString("DriverVersion");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not read network driver versions.");
        }

        return map;
    }

    private int? ReadWifiSignalPercent()
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "netsh.exe",
                Arguments = "wlan show interfaces",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(psi);
            var output = process?.StandardOutput.ReadToEnd() ?? string.Empty;
            process?.WaitForExit(3000);

            foreach (var line in output.Split('\n'))
            {
                if (line.Contains("Signal", StringComparison.OrdinalIgnoreCase))
                {
                    var digits = new string(line.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var pct))
                    {
                        return pct;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "netsh wlan signal read failed.");
        }

        return null;
    }

    private static NetworkAdapterType MapType(NetworkInterfaceType type) => type switch
    {
        NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet => NetworkAdapterType.Ethernet,
        NetworkInterfaceType.Wireless80211 => NetworkAdapterType.WiFi,
        _ => NetworkAdapterType.Unknown,
    };

    private static string FormatMac(PhysicalAddress address)
    {
        var bytes = address.GetAddressBytes();
        return bytes.Length == 0 ? "—" : string.Join(":", bytes.Select(b => b.ToString("X2")));
    }
}
