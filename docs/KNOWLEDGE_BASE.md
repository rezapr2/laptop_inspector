# Laptop Inspector — Developer Knowledge Base

Everything you need to develop, build, debug and extend this project on a **fresh Windows machine**. Read this once end-to-end before your first change; after that use it as a reference.

> This project was authored on macOS (where WPF cannot compile). The **first build on Windows is a shakeout pass** — see [§11 First-build checklist](#11-first-build-shakeout-checklist).

---

## Table of contents

1. [What this app is](#1-what-this-app-is)
2. [Set up a new Windows dev machine](#2-set-up-a-new-windows-dev-machine)
3. [Build, run, test, publish](#3-build-run-test-publish)
4. [Solution layout](#4-solution-layout)
5. [How it boots — startup & DI flow](#5-how-it-boots--startup--di-flow)
6. [Navigation & MVVM view-location](#6-navigation--mvvm-view-location)
7. [Subsystem deep-dive](#7-subsystem-deep-dive)
8. [Recipes (how to add things)](#8-recipes-how-to-add-things)
9. [Coding conventions](#9-coding-conventions)
10. [Dependencies](#10-dependencies)
11. [First-build shakeout checklist](#11-first-build-shakeout-checklist)
12. [Runtime data & logging](#12-runtime-data--logging)
13. [Troubleshooting](#13-troubleshooting)
14. [Extension roadmap](#14-extension-roadmap)

---

## 1. What this app is

A Windows desktop tool to **inspect a pre-owned laptop before buying it**: gather specs, run automated hardware diagnostics, guide a manual checklist, compute a 0–100 health score, and export a report (PDF/JSON/CSV).

- **.NET 8 · WPF · MVVM · DI · Serilog**
- **Windows-only** — depends on WPF, WMI (`System.Management`), and LibreHardwareMonitor's kernel driver.
- **Run elevated** — the manifest requests Administrator so sensors/SMART/thermals read fully.

---

## 2. Set up a new Windows dev machine

Install, in order:

1. **Windows 10 (1809+) or Windows 11.**
2. **.NET 8 SDK** — https://dotnet.microsoft.com/download/dotnet/8.0
   Verify: `dotnet --info` should list an `8.0.x` SDK.
3. **One IDE:**
   - **Visual Studio 2022** (17.8+) with the **“.NET desktop development”** workload (gives you the WPF designer, XAML hot reload, test runner), **or**
   - **VS Code** + the **C# Dev Kit** extension (no visual XAML designer, but builds/debug/test work), **or**
   - **JetBrains Rider** (excellent WPF + XAML support).
4. **Git** — https://git-scm.com
5. *(Optional)* **Segoe Fluent Icons** — preinstalled on Windows 11. On Windows 10 the app automatically falls back to **Segoe MDL2 Assets** (also preinstalled). No action needed.
6. *(Optional)* **NuGet** works out of the box via `dotnet restore`; no extra feed configuration required — all packages are on nuget.org.

No database, no external services, nothing else to provision.

---

## 3. Build, run, test, publish

From the solution root (`LaptopInspector/`):

```powershell
dotnet restore                                   # pull NuGet packages
dotnet build -c Release                          # build all 3 projects

# Run the app. Launch an ELEVATED terminal (Run as administrator) so sensors work.
dotnet run --project src/LaptopInspector.App -c Release

dotnet test                                      # run the xUnit suite
```

**In Visual Studio:** open `LaptopInspector.sln`, set **LaptopInspector.App** as startup project, press **F5**. VS will re-prompt for elevation because of the manifest — accept it. (To debug elevated, run VS itself as Administrator.)

**Publish a self-contained EXE** (no .NET install needed on the target laptop being inspected):

```powershell
dotnet publish src/LaptopInspector.App -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
# output: src/LaptopInspector.App/bin/Release/net8.0-windows/win-x64/publish/LaptopInspector.exe
```

Put third-party diagnostic plugins in a `Plugins/` folder **next to the published EXE**.

---

## 4. Solution layout

```
LaptopInspector/
├─ LaptopInspector.sln
├─ Directory.Build.props            # shared TFM (net8.0-windows), nullable, langversion, doc-gen
├─ README.md                        # product overview + feature matrix
├─ docs/KNOWLEDGE_BASE.md           # ← this file
├─ src/
│  ├─ LaptopInspector.Core/         # Pure logic. NO WPF. Unit-testable. Reusable.
│  │  ├─ Models/                    # DTOs: SystemInfo, BatteryInfo, StorageDevice, HealthScore, …
│  │  ├─ Abstractions/              # Service contracts (I*Service, IReportExporter)
│  │  ├─ Services/
│  │  │  ├─ Wmi/WmiHelper.cs        # defensive WQL wrapper
│  │  │  ├─ *Service.cs             # WMI / LHM / powercfg implementations
│  │  │  ├─ HealthScoreService.cs   # the scoring engine (unit-tested)
│  │  │  ├─ Export/                 # PdfReportExporter (QuestPDF), Json, Csv
│  │  │  └─ Formatting/HumanReadable.cs
│  │  ├─ Diagnostics/
│  │  │  ├─ IDiagnosticModule.cs    # the plugin contract
│  │  │  ├─ DiagnosticModuleBase.cs # base: timing/cancel/exception→result
│  │  │  ├─ DiagnosticContext.cs    # services + scratch bag handed to modules
│  │  │  ├─ DiagnosticModuleRegistry.cs  # DI + external-DLL discovery
│  │  │  └─ Modules/                # built-in modules (battery, SMART, thermal, cpu stress, …)
│  │  └─ DependencyInjection/CoreServiceCollectionExtensions.cs  # AddLaptopInspectorCore()
│  └─ LaptopInspector.App/          # WPF presentation layer
│     ├─ App.xaml(.cs)              # composition root: Generic Host, Serilog, DI, DataTemplates
│     ├─ MainWindow.xaml(.cs)       # sidebar shell + content host
│     ├─ app.manifest               # requestedExecutionLevel = requireAdministrator
│     ├─ Infrastructure/            # Navigation, Theme, Dialog, ReportBuilder, InspectionSession, Fullscreen
│     ├─ ViewModels/                # one VM per page + shell VM + small item VMs
│     ├─ Views/                     # one View (UserControl) per VM + FullscreenTestWindow
│     ├─ Converters/                # value converters (status→brush, bytes, color→brush, …)
│     ├─ Themes/                    # Colors.Dark.xaml, Colors.Light.xaml, Controls.xaml
│     └─ Plugins/                   # drop-in folder for external module DLLs (README inside)
└─ tests/
   └─ LaptopInspector.Tests/        # xUnit: HealthScore, CPU-gen parser, HumanReadable
```

**Golden rule:** `Core` must never reference WPF. If you need `System.Windows.*`, it belongs in `App`. This keeps Core testable and reusable (e.g. a future CLI).

---

## 5. How it boots — startup & DI flow

`App.OnStartup` ([App.xaml.cs](../src/LaptopInspector.App/App.xaml.cs)):

1. Configures **Serilog** (console + rolling file in `%AppData%/LaptopInspector/logs`).
2. Builds the **Generic Host** (`Host.CreateDefaultBuilder().UseSerilog().ConfigureServices(...)`).
3. `ConfigureServices` calls **`services.AddLaptopInspectorCore()`** (registers all hardware services, exporters, diagnostic modules, the `DiagnosticContext` factory with elevation state, and the registry) then registers **presentation services** (`INavigationService`, `IThemeService`, `IDialogService`, `IReportBuilder`, `IInspectionSession`, `IFullscreenTestService`) and **all view-models + `MainWindow`** as singletons.
4. Starts the host, calls `registry.LoadPlugins(<BaseDir>/Plugins)`.
5. Resolves `MainWindow`, sets its `DataContext` to `MainViewModel`, shows it.

On exit, `_host.StopAsync()` disposes singletons — importantly `LibreHardwareSensorService`, which closes the hardware-monitor handle.

**Service lifetimes:** everything is a **singleton**. Hardware services cache nothing dangerous, and page VMs hold live state (timers, collected results), so singletons are intentional. If you add a VM that must reset per navigation, register it `Transient` and adjust the navigation service accordingly.

---

## 6. Navigation & MVVM view-location

There is **no `Frame`/`Page`**. Navigation swaps a view-model; WPF picks the view.

- **Sidebar:** `MainViewModel.NavigationItems` is a list of `NavigationItem { Title, Glyph, Target (VM Type), Group }`. `MainWindow.xaml` binds a grouped `ListBox` to it.
- **Selecting an item** sets `MainViewModel.SelectedItem`; the generated `OnSelectedItemChanged` calls `INavigationService.NavigateToAsync(item.Target)`.
- **`NavigationService`** ([NavigationService.cs](../src/LaptopInspector.App/Infrastructure/NavigationService.cs)) resolves the VM from DI, assigns it to the observable `CurrentViewModel`, then calls `viewModel.OnActivatedAsync()` (which runs `LoadAsync()` **once** — lazy first-load).
- **`MainWindow`** hosts `<ContentControl Content="{Binding Navigation.CurrentViewModel}"/>`.
- **View-location:** `App.xaml` declares `<DataTemplate DataType="{x:Type vm:XxxViewModel}"><views:XxxView/></DataTemplate>` for every page. WPF renders the matching view automatically — you never `new` a view.

**Page lifecycle hook:** override `ViewModelBase.LoadAsync()` for first-show data loading. Call `InvalidateActivation()` + `OnActivatedAsync()` to force a reload (see `DashboardViewModel.RefreshAsync`).

---

## 7. Subsystem deep-dive

### 7.1 WMI access — [WmiHelper.cs](../src/LaptopInspector.Core/Services/Wmi/WmiHelper.cs)
All WMI goes through `WmiHelper.Query(wql, scope)` which returns a **materialised `List`** and never throws on a missing property (extension getters `GetString/GetLong/GetInt/GetBool/GetDateTime` all swallow and fall back). Namespaces used:
- `root\CIMV2` (default): `Win32_ComputerSystem`, `Win32_BIOS`, `Win32_Processor`, `Win32_VideoController`, `Win32_PhysicalMemory`, `Win32_OperatingSystem`, `SoftwareLicensingProduct`, `Win32_PnPEntity`, `Win32_PnPSignedDriver`, `Win32_DiskDrive`, `Win32_Battery`.
- `root\CIMV2\Security\MicrosoftTpm`: `Win32_Tpm`.
- `root\WMI`: `BatteryStaticData`, `BatteryFullChargedCapacity`, `BatteryCycleCount`.
- `root\Microsoft\Windows\Storage`: `MSFT_PhysicalDisk`, `MSFT_StorageReliabilityCounter`.

WMI calls block, so services wrap them in `Task.Run`.

### 7.2 Sensors — [LibreHardwareSensorService.cs](../src/LaptopInspector.Core/Services/LibreHardwareSensorService.cs)
Wraps LibreHardwareMonitor's `Computer`. `Open()` loads a **kernel driver (needs admin)**. `ReadAll()` runs an `IVisitor` (`UpdateVisitor`) that calls `hardware.Update()` on every node + sub-node, then maps `ISensor`s to our `SensorReading`. It's `IDisposable` — the DI container closes it on shutdown. The `SensorType → (SensorKind, Unit)` map is the single place to extend units.

### 7.3 Battery — [BatteryService.cs](../src/LaptopInspector.Core/Services/BatteryService.cs)
Design/full-charge capacity, cycles from `root\WMI`; live charge/state/runtime from `Win32_Battery`. `HealthPercent = FullCharge / Design`. `GenerateBatteryReportAsync` shells out to `powercfg /batteryreport /output <path>` and returns the HTML path.

### 7.4 Storage — [WmiStorageService.cs](../src/LaptopInspector.Core/Services/WmiStorageService.cs)
`MSFT_PhysicalDisk` for identity/bus/media/health; `MSFT_StorageReliabilityCounter` (matched by `DeviceId`) for temp/power-on-hours/wear. Falls back to `Win32_DiskDrive` if the Storage provider is unavailable.
> **Known gap:** `TotalBytesWritten` (TBW) is left `null`. There is no portable WMI property for it; reading it requires an NVMe SMART/Identify log via `DeviceIoControl`. This is the natural first “new module” to build.

### 7.5 Health scoring — [HealthScoreService.cs](../src/LaptopInspector.Core/Services/HealthScoreService.cs)
Pure, deterministic, unit-tested. Each present signal is normalised to 0–100 and weighted; **missing signals are dropped and remaining weights renormalised**. Default weights:

| Component | Weight |
|---|---|
| Battery | 0.25 |
| Storage / SMART | 0.25 |
| CPU Thermals | 0.15 |
| Manual Checklist | 0.15 |
| Drivers / Devices | 0.10 |
| Memory | 0.05 |
| Windows Activation | 0.05 |

Rating bands: ≥90 Excellent · ≥75 Very Good · ≥60 Good · ≥40 Fair · else Poor. To tune, edit the `*Weight` consts and the per-signal `Score*` methods, then update `HealthScoreServiceTests`.

### 7.6 Export pipeline — [Services/Export/](../src/LaptopInspector.Core/Services/Export/)
Three `IReportExporter`s keyed by `ReportFormat` (Pdf/Json/Csv). `ReportViewModel` injects `IEnumerable<IReportExporter>` and selects by format. **QuestPDF** needs a licence flag — set once in `PdfReportExporter`’s static constructor (`QuestPDF.Settings.License = LicenseType.Community`). The report object is assembled by `ReportBuilder` (fresh hardware read + session checklist + recorded diagnostic results + computed score).

### 7.7 Theming — [Themes/](../src/LaptopInspector.App/Themes/) + [ThemeService.cs](../src/LaptopInspector.App/Infrastructure/ThemeService.cs)
`Colors.Dark.xaml` and `Colors.Light.xaml` define the **same brush keys** with different values. `ThemeService.SetTheme` swaps the merged colour dictionary at runtime; every brush is referenced with **`DynamicResource`** so the UI recolours instantly. `Controls.xaml` holds shared styles (`Card`, `PrimaryButton`, `SubtleButton`, `NavItemStyle`, typography, `Chip`) and font families (`SymbolFont`, `AppFont`). **Always reference colours via `DynamicResource`, never a hard-coded hex.**

Brush keys available: `WindowBackgroundBrush`, `SidebarBrush`, `SurfaceBrush`, `SurfaceAltBrush`, `BorderBrush`, `TextPrimaryBrush`, `TextSecondaryBrush`, `AccentBrush`, `AccentForegroundBrush`, `SuccessBrush`, `WarningBrush`, `DangerBrush`.

### 7.8 Converters — [Converters/](../src/LaptopInspector.App/Converters/)
Registered in `App.xaml` with keys: `BoolToVisibility`, `InverseBoolToVisibility`, `InverseBool`, `StatusToBrush`, `SmartToBrush`, `ScoreToBrush`, `Bytes`, `ColorToBrush`, `KeyWidth`. Brush-returning converters resolve themed brushes by key via `ThemeBrush.Resolve` so they respect the active theme.

---

## 8. Recipes (how to add things)

### 8.1 Add a new **diagnostic module** (the common case)
1. Create `Core/Diagnostics/Modules/MyModule.cs` deriving `DiagnosticModuleBase`; implement `Id`, `Title`, `Category`, `Order`, optionally `RequiresAdministrator`, and `ExecuteAsync`. Use `context.SystemInfo/Battery/Storage/Sensors/Network/DeviceHealth`; return `Result(status, summary, details)`.
2. Register it in `CoreServiceCollectionExtensions.AddLaptopInspectorCore`:
   ```csharp
   services.AddDiagnosticModule<MyModule>();
   ```
3. Done — it appears on the **Diagnostics** page automatically (grouped by `Category`) and its result feeds the report/session. No UI changes needed.

**External plugin variant:** ship a class library with a **public parameterless** `IDiagnosticModule`, drop the DLL in `Plugins/`. `DiagnosticModuleRegistry.LoadPlugins` discovers it at startup. See [../src/LaptopInspector.App/Plugins/README.md](../src/LaptopInspector.App/Plugins/README.md).

### 8.2 Add a new **page** (VM + View)
1. **VM:** `ViewModels/FooViewModel.cs : ViewModelBase`, override `Title`/`Glyph`, put load logic in `LoadAsync()`, use `[ObservableProperty]`/`[RelayCommand]`.
2. **View:** `Views/FooView.xaml` (`UserControl`) + `FooView.xaml.cs` (`InitializeComponent()`).
3. **Wire the template** in `App.xaml`:
   ```xml
   <DataTemplate DataType="{x:Type vm:FooViewModel}"><views:FooView/></DataTemplate>
   ```
4. **Register in DI** in `App.ConfigureServices`: `services.AddSingleton<FooViewModel>();`
5. **Add a nav item** in `MainViewModel.BuildItems`:
   ```csharp
   new() { Title = "Foo", Glyph = "\uE9XX", Target = typeof(FooViewModel), Group = "Hardware" },
   ```
   (Glyph = a Segoe Fluent Icons / MDL2 code point.)

### 8.3 Add a new **hardware service**
1. Interface in `Core/Abstractions/IFooService.cs`.
2. Implementation in `Core/Services/FooService.cs` (mark `[SupportedOSPlatform("windows")]` if it touches WMI/registry).
3. Register in `AddLaptopInspectorCore`: `services.TryAddSingleton<IFooService, FooService>();`
4. Inject it into VMs / `DiagnosticContext` as needed.

### 8.4 Add a new **export format**
Implement `IReportExporter` (set `Format`/`FileExtension`), register `services.AddSingleton<IReportExporter, FooExporter>()`, and add a button/command in `ReportViewModel`.

### 8.5 Add a **value converter**
Create it in `Converters/`, then register an instance in `App.xaml` resources with an `x:Key`. Prefer `ThemeBrush.Resolve(...)` for anything returning a brush.

---

## 9. Coding conventions

- **Nullable reference types on**, **implicit usings on**, **XML docs generated** (`Directory.Build.props`). Add `///` summaries to public types/members (CS1591 is silenced so it won’t spam, but write them anyway).
- **MVVM only** — no business logic in code-behind. The only code-behind that does real work is input-capture views (`KeyboardTestView` key events, `FullscreenTestWindow`) — that’s deliberate and acceptable.
- **CommunityToolkit.Mvvm source generators:** `[ObservableProperty]` on a `private` field → generates the public property; the class must be `partial`. `[RelayCommand]` on a method → generates `XxxCommand`.
- **Async:** suffix `Async`, take a `CancellationToken` where it makes sense, and use `ConfigureAwait(true)` in VMs (they need the UI thread) / `ConfigureAwait(false)` in Core services.
- **DI lifetimes:** services and VMs are singletons (see §5).
- **WMI/registry code** must be null-safe (use `WmiHelper` getters) and `[SupportedOSPlatform("windows")]`.
- **No hard-coded colours in XAML** — use `DynamicResource` brush keys.
- **Keep `Core` WPF-free.**

---

## 10. Dependencies

Pinned in the `.csproj` files (all from nuget.org):

| Package | Version | Where | Why |
|---|---|---|---|
| CommunityToolkit.Mvvm | 8.4.0 | App | MVVM source generators |
| Microsoft.Extensions.Hosting | 8.0.1 | App | Generic Host / DI |
| Serilog(.Extensions.Hosting/.Sinks.Console/.File) | 4.2.0 / 8.0.0 / 6.0.0 | App | logging |
| System.Management | 8.0.0 | Core | WMI (WQL) |
| LibreHardwareMonitorLib | 0.9.4 | Core | temperatures, clocks, fans, voltages, power |
| QuestPDF | 2024.12.3 | Core | PDF report generation |
| Microsoft.Extensions.DependencyInjection.Abstractions | 8.0.2 | Core | DI attributes/TryAdd |
| Microsoft.Extensions.Logging.Abstractions | 8.0.2 | Core | ILogger in services/modules |
| xunit / xunit.runner.visualstudio / Microsoft.NET.Test.Sdk / Moq | 2.9.2 / 2.8.2 / 17.12.0 / 4.20.72 | Tests | unit testing |

To update safely: bump one package, `dotnet build`, `dotnet test`, run the app, commit.

---

## 11. First-build shakeout checklist

The code was written without a Windows compiler available, so verify these on the **first `dotnet build` on Windows**. They’re the most likely (small) fix-ups:

- [ ] **NuGet restore succeeds** — if a pinned version 404s, pick the nearest available and rebuild.
- [ ] **LibreHardwareMonitorLib API** (`LibreHardwareSensorService`) — confirm `Computer` flag names (`IsCpuEnabled`, `IsStorageEnabled`, `IsBatteryEnabled`, `IsControllerEnabled`, …) and the `IVisitor`/`Computer.Accept/Traverse` signatures match 0.9.4. Adjust if a member was renamed.
- [ ] **QuestPDF API** (`PdfReportExporter`) — 2024.x fluent surface: `Document.Create`, `page.Header/Content/Footer`, `Table`, `.Background("#hex")`, `.PaddingRight(float)`, `text.CurrentPageNumber()`. Fix any renamed method.
- [ ] **WMI class availability** — `MSFT_StorageReliabilityCounter`, `BatteryStaticData`, `BatteryCycleCount` don’t exist on every machine/driver. Code already guards with try/catch; just confirm no crash and that fields degrade to “—”.
- [ ] **Run elevated** — without admin, `LibreHardwareSensorService.Open()` returns no data and thermal/stress modules report “requires administrator”. That’s expected; test both elevated and not.
- [ ] **Segoe Fluent Icons** — present on Win11; on Win10 confirm the MDL2 fallback glyphs render (no empty boxes in the sidebar).
- [ ] **`InternalsVisibleTo`** — `LaptopInspector.Core.csproj` exposes internals to `LaptopInspector.Tests` so `WmiSystemInfoService.DetectCpuGeneration` is testable. Confirm `dotnet test` compiles.
- [ ] **Manifest elevation** — first run should trigger a UAC prompt (from `app.manifest`). If you want to launch without elevation during rapid UI iteration, temporarily set `level="asInvoker"`.
- [ ] **`dotnet test` green** — 3 test classes should pass; they don’t touch hardware.

Log anything you change here so the README feature matrix stays accurate.

---

## 12. Runtime data & logging

| What | Location |
|---|---|
| Logs (rolling, 7-day) | `%AppData%\LaptopInspector\logs\log-*.txt` |
| Battery HTML report | `Documents\LaptopInspector\reports\battery-report-*.html` |
| Exported reports (PDF/JSON/CSV) | user-chosen via Save dialog (default name suggested) |
| External plugins | `Plugins\` next to the executable |

Serilog also writes to the console when run from a terminal. Bump `MinimumLevel` in `App.OnStartup` for more/less detail.

---

## 13. Troubleshooting

- **“No sensors available” / empty temps** → not elevated. Relaunch as Administrator (or run the IDE elevated to F5-debug with sensors).
- **Dashboard shows lots of “Unknown”** → WMI query failed or class missing; check the log. Some values (Secure Boot via registry, TPM namespace) are legitimately absent on some machines.
- **Theme toggle does nothing** → a brush was referenced with `StaticResource` instead of `DynamicResource`, or a new brush key is missing from one of the two colour dictionaries (they must define identical keys).
- **New page is blank** → missing `DataTemplate` in `App.xaml`, or the VM isn’t registered in DI.
- **New module doesn’t appear** → not registered via `AddDiagnosticModule<T>()` (in-process) or the plugin DLL lacks a public parameterless ctor / isn’t in `Plugins/`.
- **Keyboard test doesn’t light keys** → the view needs focus; click it first (the code-behind focuses on load, and marks key events handled to suppress Tab traversal).
- **QuestPDF throws about licence** → ensure the static ctor in `PdfReportExporter` set `LicenseType.Community` (it does; don’t remove it).

---

## 14. Extension roadmap

Designed as clean plugin points — build each as an `IDiagnosticModule` (+ a page if it needs custom UI), no changes to shipped code:

- **Storage TBW / NVMe log** via `DeviceIoControl` (`IOCTL_STORAGE_QUERY_PROPERTY` / NVMe SMART log) — fills the one known data gap.
- **Webcam** (list devices, live preview, snapshot) — `Windows.Media.Capture` / `MediaFoundation`.
- **Microphone / Speakers** (level meter, record/playback, L/R/stereo) — `NAudio`.
- **Bluetooth / USB / HDMI** live device pages — `Windows.Devices.Enumeration` watchers or WMI `__InstanceOperationEvent`.
- **Wi-Fi speed test** — optional network throughput module.
- **Future:** fingerprint reader, LTE modem, NFC, TPM attestation, AI-assisted diagnosis — all fit the same module contract.

When you finish one, move its row in the README feature matrix from ⏳ to ✅.
