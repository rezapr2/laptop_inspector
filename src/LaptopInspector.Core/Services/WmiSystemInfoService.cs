using System.Runtime.Versioning;
using System.Text.RegularExpressions;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Wmi;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace LaptopInspector.Core.Services;

/// <summary>WMI/registry-backed implementation of <see cref="ISystemInfoService"/>.</summary>
[SupportedOSPlatform("windows")]
public sealed partial class WmiSystemInfoService : ISystemInfoService
{
    private readonly ILogger<WmiSystemInfoService> _logger;

    public WmiSystemInfoService(ILogger<WmiSystemInfoService> logger) => _logger = logger;

    public Task<SystemInfo> GetSystemInfoAsync(CancellationToken cancellationToken = default)
        // WMI is synchronous/blocking; run it off the UI thread.
        => Task.Run(() =>
        {
            var (manufacturer, model, systemType) = ReadComputerSystem();
            return new SystemInfo
            {
                Manufacturer = manufacturer,
                Model = model,
                SystemType = systemType,
                SerialNumber = ReadSerialNumber(),
                Bios = ReadBios(),
                Windows = ReadWindows(),
                Cpu = ReadCpu(),
                Gpus = ReadGpus(),
                Memory = ReadMemory(),
            };
        }, cancellationToken);

    private (string Manufacturer, string Model, string SystemType) ReadComputerSystem()
    {
        foreach (var cs in WmiHelper.Query("SELECT Manufacturer, Model, SystemType FROM Win32_ComputerSystem"))
        {
            return (cs.GetString("Manufacturer"), cs.GetString("Model"), cs.GetString("SystemType"));
        }

        return ("Unknown", "Unknown", "Unknown");
    }

    private string ReadSerialNumber()
    {
        foreach (var bios in WmiHelper.Query("SELECT SerialNumber FROM Win32_BIOS"))
        {
            return bios.GetString("SerialNumber");
        }

        return "Unknown";
    }

    private BiosInfo ReadBios()
    {
        string manufacturer = "Unknown", version = "Unknown";
        DateTimeOffset? release = null;

        foreach (var bios in WmiHelper.Query(
            "SELECT Manufacturer, SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS"))
        {
            manufacturer = bios.GetString("Manufacturer");
            version = bios.GetString("SMBIOSBIOSVersion");
            release = bios.GetDateTime("ReleaseDate");
        }

        bool? virtualization = null;
        foreach (var cpu in WmiHelper.Query(
            "SELECT VirtualizationFirmwareEnabled FROM Win32_Processor"))
        {
            virtualization = cpu.GetBool("VirtualizationFirmwareEnabled");
        }

        return new BiosInfo
        {
            Manufacturer = manufacturer,
            Version = version,
            ReleaseDate = release,
            SecureBootEnabled = ReadSecureBoot(),
            TpmVersion = ReadTpmVersion(),
            VirtualizationEnabled = virtualization,
        };
    }

    private bool? ReadSecureBoot()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\SecureBoot\State");
            var value = key?.GetValue("UEFISecureBootEnabled");
            return value is int i ? i == 1 : null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not read Secure Boot state.");
            return null;
        }
    }

    private string ReadTpmVersion()
    {
        try
        {
            foreach (var tpm in WmiHelper.Query(
                "SELECT SpecVersion FROM Win32_Tpm", @"root\CIMV2\Security\MicrosoftTpm"))
            {
                // SpecVersion looks like "2.0, 0, 1.38".
                var spec = tpm.GetString("SpecVersion");
                return spec.Split(',')[0].Trim();
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "TPM namespace unavailable.");
        }

        return "Not present";
    }

    private WindowsInfo ReadWindows()
    {
        var info = new WindowsInfo();
        foreach (var os in WmiHelper.Query(
            "SELECT Caption, Version, BuildNumber, OSArchitecture, InstallDate, LastBootUpTime FROM Win32_OperatingSystem"))
        {
            var boot = os.GetDateTime("LastBootUpTime");
            info = new WindowsInfo
            {
                Edition = os.GetString("Caption"),
                Version = os.GetString("Version"),
                Build = os.GetString("BuildNumber"),
                Architecture = os.GetString("OSArchitecture"),
                InstallDate = os.GetDateTime("InstallDate"),
                Uptime = boot is { } b ? DateTimeOffset.Now - b : TimeSpan.Zero,
                Activation = ReadActivation(),
            };
        }

        return info;
    }

    private ActivationStatus ReadActivation()
    {
        try
        {
            foreach (var lic in WmiHelper.Query(
                "SELECT LicenseStatus FROM SoftwareLicensingProduct " +
                "WHERE ApplicationID = '55c92734-d682-4d71-983e-d6ec3f16059f' " +
                "AND PartialProductKey IS NOT NULL"))
            {
                return lic.GetInt("LicenseStatus") switch
                {
                    1 => ActivationStatus.Licensed,
                    0 => ActivationStatus.Unlicensed,
                    2 => ActivationStatus.OutOfBox,
                    3 => ActivationStatus.OutOfTolerance,
                    5 => ActivationStatus.Notification,
                    _ => ActivationStatus.Unknown,
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not query activation status.");
        }

        return ActivationStatus.Unknown;
    }

    private CpuInfo ReadCpu()
    {
        foreach (var cpu in WmiHelper.Query(
            "SELECT Name, Manufacturer, NumberOfCores, NumberOfLogicalProcessors, " +
            "MaxClockSpeed, L2CacheSize, L3CacheSize, SocketDesignation FROM Win32_Processor"))
        {
            var name = cpu.GetString("Name");
            return new CpuInfo
            {
                Name = name,
                Manufacturer = cpu.GetString("Manufacturer"),
                Generation = DetectCpuGeneration(name),
                CoreCount = cpu.GetInt("NumberOfCores"),
                ThreadCount = cpu.GetInt("NumberOfLogicalProcessors"),
                MaxClockMhz = cpu.GetInt("MaxClockSpeed"),
                L2CacheKb = cpu.GetInt("L2CacheSize"),
                L3CacheKb = cpu.GetInt("L3CacheSize"),
                Socket = cpu.GetString("SocketDesignation"),
            };
        }

        return new CpuInfo();
    }

    /// <summary>
    /// Best-effort marketing-generation detection by parsing the model string.
    /// Handles Intel Core (i5-1135G7 → 11th Gen), Intel Core Ultra and AMD Ryzen.
    /// </summary>
    internal static string DetectCpuGeneration(string cpuName)
    {
        if (string.IsNullOrWhiteSpace(cpuName))
        {
            return "Unknown";
        }

        // Intel Core Ultra (Meteor Lake and newer): "Core Ultra 7 155H".
        if (cpuName.Contains("Core Ultra", StringComparison.OrdinalIgnoreCase))
        {
            return "Intel Core Ultra";
        }

        // Classic Intel Core: i7-1165G7 / i5-8250U / i9-13900K → digits after the dash.
        var intel = IntelModelRegex().Match(cpuName);
        if (intel.Success)
        {
            var digits = intel.Groups["num"].Value;
            // SKU generation encoding: 5-digit → first two digits (e.g. 13900 → 13).
            // 4-digit → two digits when it starts with 1 (1065/1165/1240 → 10/11/12),
            // otherwise a single digit (8250 → 8, 4200 → 4).
            var gen = digits.Length switch
            {
                5 => digits[..2],
                4 => digits[0] == '1' ? digits[..2] : digits[..1],
                _ => digits,
            };

            if (int.TryParse(gen, out var g) && g is > 0 and < 100)
            {
                return $"Intel {g}{Ordinal(g)} Gen";
            }
        }

        // AMD Ryzen: "Ryzen 7 5800H" → leading digit of the 4-digit number.
        var ryzen = RyzenModelRegex().Match(cpuName);
        if (ryzen.Success)
        {
            var series = ryzen.Groups["num"].Value;
            return $"AMD Ryzen {series[0]}000 series";
        }

        return "Unknown";
    }

    private static string Ordinal(int n) => (n % 100) switch
    {
        11 or 12 or 13 => "th",
        _ => (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" },
    };

    private GpuInfo[] ReadGpus()
    {
        var gpus = new List<GpuInfo>();
        foreach (var gpu in WmiHelper.Query(
            "SELECT Name, DriverVersion, DriverDate, AdapterRAM, VideoProcessor, " +
            "CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController"))
        {
            var h = gpu.GetInt("CurrentHorizontalResolution");
            var v = gpu.GetInt("CurrentVerticalResolution");
            var refresh = gpu.GetInt("CurrentRefreshRate");
            gpus.Add(new GpuInfo
            {
                Name = gpu.GetString("Name"),
                DriverVersion = gpu.GetString("DriverVersion"),
                DriverDate = gpu.GetDateTime("DriverDate"),
                AdapterRamBytes = gpu.GetLong("AdapterRAM"),
                VideoProcessor = gpu.GetString("VideoProcessor"),
                CurrentResolution = h > 0 && v > 0 ? $"{h} x {v}" : "Unknown",
                RefreshRateHz = refresh > 0 ? refresh : null,
            });
        }

        return gpus.ToArray();
    }

    private MemoryInfo ReadMemory()
    {
        var modules = new List<MemoryModule>();
        long total = 0;
        foreach (var mem in WmiHelper.Query(
            "SELECT Manufacturer, PartNumber, Capacity, Speed, ConfiguredClockSpeed, " +
            "SMBIOSMemoryType, FormFactor, DeviceLocator FROM Win32_PhysicalMemory"))
        {
            var capacity = mem.GetLong("Capacity");
            total += capacity;
            modules.Add(new MemoryModule
            {
                Manufacturer = mem.GetString("Manufacturer"),
                PartNumber = mem.GetString("PartNumber"),
                CapacityBytes = capacity,
                SpeedMhz = mem.GetInt("Speed"),
                ConfiguredSpeedMhz = mem.GetInt("ConfiguredClockSpeed"),
                MemoryType = MapMemoryType(mem.GetInt("SMBIOSMemoryType")),
                FormFactor = MapFormFactor(mem.GetInt("FormFactor")),
                DeviceLocator = mem.GetString("DeviceLocator"),
            });
        }

        var slots = 0;
        foreach (var array in WmiHelper.Query("SELECT MemoryDevices FROM Win32_PhysicalMemoryArray"))
        {
            slots += array.GetInt("MemoryDevices");
        }

        return new MemoryInfo
        {
            TotalBytes = total,
            SlotsTotal = slots > 0 ? slots : modules.Count,
            SlotsUsed = modules.Count,
            Modules = modules,
        };
    }

    private static string MapMemoryType(int smbios) => smbios switch
    {
        20 => "DDR",
        21 => "DDR2",
        24 => "DDR3",
        26 => "DDR4",
        34 => "DDR5",
        _ => "Unknown",
    };

    private static string MapFormFactor(int formFactor) => formFactor switch
    {
        8 => "DIMM",
        12 => "SODIMM",
        _ => "Unknown",
    };

    [GeneratedRegex(@"i[3579]-(?<num>\d{4,5})", RegexOptions.IgnoreCase)]
    private static partial Regex IntelModelRegex();

    [GeneratedRegex(@"Ryzen\s+\d\s+(?<num>\d{4})", RegexOptions.IgnoreCase)]
    private static partial Regex RyzenModelRegex();
}
