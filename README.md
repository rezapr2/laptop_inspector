# Laptop Inspector

A modern Windows desktop application for **testing and evaluating pre-owned Windows laptops before purchase**. It gathers hardware specifications, runs automated diagnostics, guides you through a manual inspection checklist, computes an overall condition score (0–100), and exports a professional report.

Built with **.NET 8 + WPF (MVVM)**, Fluent-style dark/light UI, dependency injection, Serilog logging and a **plugin architecture** so new diagnostic modules can be added without touching existing code.

> ⚠️ **Platform:** This is a Windows-only application (WPF + WMI + LibreHardwareMonitor). It must be **built and run on Windows 10/11**. It will not build on macOS/Linux. The project was authored on macOS; compile it on Windows with the .NET 8 SDK or Visual Studio 2022.

> 📘 **Developers:** start with the [Developer Knowledge Base](docs/KNOWLEDGE_BASE.md) — new-machine setup, architecture, how-to recipes, conventions, and the first-build shakeout checklist.

---

## Requirements

- Windows 10 (1809+) or Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or Visual Studio 2022 17.8+ with the *.NET desktop development* workload)
- **Run as Administrator** for full sensor/SMART/thermal data (the app manifest requests elevation automatically)

## Build & run

```powershell
# from the solution root
dotnet restore
dotnet build -c Release

# run the app (must be on Windows)
dotnet run --project src/LaptopInspector.App -c Release

# run the unit tests
dotnet test
```

Or open `LaptopInspector.sln` in Visual Studio, set **LaptopInspector.App** as the startup project, and press F5.

Logs are written to `%AppData%/LaptopInspector/logs`. Generated battery reports and exports default to `Documents/LaptopInspector`.

---

## Architecture

```
LaptopInspector.sln
├─ src/
│  ├─ LaptopInspector.Core/          # No WPF — unit-testable domain + services
│  │  ├─ Models/                     # SystemInfo, BatteryInfo, StorageDevice, HealthScore, …
│  │  ├─ Abstractions/               # Service interfaces (ISystemInfoService, IBatteryService, …)
│  │  ├─ Services/                   # WMI / LibreHardwareMonitor / powercfg implementations
│  │  │  ├─ Wmi/                     # Defensive WMI query helper
│  │  │  ├─ Export/                  # PDF (QuestPDF), JSON, CSV exporters
│  │  │  └─ Formatting/              # Byte / duration humanisers
│  │  ├─ Diagnostics/                # Plugin engine: IDiagnosticModule, registry, context
│  │  │  └─ Modules/                 # Built-in modules (battery, SMART, thermal, CPU stress, …)
│  │  └─ DependencyInjection/        # AddLaptopInspectorCore()
│  └─ LaptopInspector.App/           # WPF presentation layer
│     ├─ App.xaml(.cs)               # Generic Host: DI + Serilog composition root
│     ├─ MainWindow.xaml             # Sidebar shell + content host
│     ├─ Infrastructure/             # Navigation, Theme, Dialog, ReportBuilder, Session services
│     ├─ ViewModels/                 # One VM per page (CommunityToolkit.Mvvm)
│     ├─ Views/                      # One View per VM (auto-wired via DataTemplates)
│     ├─ Converters/                 # Status/score/bytes/color value converters
│     └─ Themes/                     # Colors.Dark, Colors.Light, Controls styles
└─ tests/
   └─ LaptopInspector.Tests/         # xUnit tests (scoring, CPU-gen parser, formatting)
```

**Key patterns**

- **MVVM** with `CommunityToolkit.Mvvm` source generators (`[ObservableProperty]`, `[RelayCommand]`).
- **Dependency Injection** via `Microsoft.Extensions.Hosting`; the Core layer registers everything through one extension method.
- **View-location by convention** — navigating swaps a `ViewModelBase`; WPF renders the matching `View` through `DataTemplate`s in `App.xaml`.
- **Async/await** throughout; blocking WMI calls run on background threads.
- **SOLID / OCP** — the diagnostic engine is open for extension via `IDiagnosticModule` and closed for modification.

### Adding a new diagnostic (plugin) module

Diagnostics are discovered two ways — no existing code changes needed:

1. **In-process:** implement `IDiagnosticModule` (or derive from `DiagnosticModuleBase`) and register it:
   ```csharp
   services.AddDiagnosticModule<MyFingerprintReaderModule>();
   ```
2. **External plugin:** ship a class library exposing a public parameterless `IDiagnosticModule`, and drop its `.dll` into a `Plugins/` folder next to the executable. `DiagnosticModuleRegistry.LoadPlugins()` loads it at startup.

This is how future modules (fingerprint reader, LTE modem, NFC, TPM attestation, AI-powered diagnostics) plug in.

---

## Feature status vs. specification

| Area | Status | Notes |
|------|--------|-------|
| Dashboard (manufacturer, model, serial, BIOS, Windows, activation, CPU, GPU, RAM, storage, battery, score) | ✅ Implemented | WMI + registry + LibreHardwareMonitor |
| CPU info, live usage graph, temperature, stress/benchmark, throttle check | ✅ Implemented | Live sparkline; 8s all-core stress module |
| RAM size/speed/manufacturer/slots + Windows Memory Diagnostic launcher | ✅ Implemented | `mdsched.exe` launcher on Diagnostics page |
| Storage: model, capacity, interface, SMART, temp, power-on hours, TBW, firmware | ✅ Implemented | `MSFT_PhysicalDisk` + reliability counters. TBW/NVMe log = ⏳ |
| Battery: design/full capacity, health %, cycles, charge, state, wear, battery report | ✅ Implemented | `root\WMI` + `powercfg /batteryreport` |
| Display test (white/black/RGB/gray, fullscreen, dead/stuck pixel, bleed) | ✅ Implemented | Fullscreen cycler window |
| Keyboard test (highlight/detect keys, show untested) | ✅ Implemented | Interactive layout, tested-count tracking |
| Sensors (CPU/GPU/SSD temps, fan, voltage, power) | ✅ Implemented | LibreHardwareMonitor, live-updating |
| Device Manager health (missing drivers, problem devices) | ✅ Implemented | `Win32_PnPEntity.ConfigManagerErrorCode` |
| Windows / BIOS info (edition, build, uptime, Secure Boot, TPM, virtualization) | ✅ Implemented | |
| Network (Ethernet/Wi-Fi, MAC, IP, driver, signal, internet) | ✅ Implemented | Service present; dedicated page = ⏳ |
| Manual checklist + weighted contribution to score | ✅ Implemented | |
| Overall Health Score (Excellent → Poor) | ✅ Implemented | Weighted, renormalising engine (unit-tested) |
| Report export: PDF / JSON / CSV | ✅ Implemented | Professional QuestPDF layout with recommendations |
| Dark/Light Fluent UI, sidebar nav, cards, progress, live graphs | ✅ Implemented | Runtime theme switch |
| Plugin extensibility | ✅ Implemented | DI + external `.dll` discovery |
| Webcam / Microphone / Speakers tests | ⏳ Scaffolded via plugin model | Add as `IDiagnosticModule` + a media view (MediaCapture / NAudio) |
| Bluetooth / USB / HDMI live device pages | ⏳ Scaffolded | `Windows.Devices`/WMI watchers slot into the module system |
| Wi-Fi speed test | ⏳ Optional | |

✅ = working · ⏳ = designed extension point, not yet fleshed out

The ⏳ items are intentionally left as clean extension points rather than stubs, so they can be delivered as independent plugin modules without disturbing the shipped code.

---

## Tech stack

.NET 8 · WPF · MVVM · CommunityToolkit.Mvvm · Microsoft.Extensions.Hosting (DI) · Serilog · WMI (`System.Management`) · LibreHardwareMonitor · QuestPDF · xUnit + Moq
