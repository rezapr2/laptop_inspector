# Plugins

Drop external diagnostic-module assemblies (`*.dll`) into this folder next to the
built executable. At startup, `DiagnosticModuleRegistry.LoadPlugins()` scans here
and registers any public type implementing
`LaptopInspector.Core.Diagnostics.IDiagnosticModule` that has a public
parameterless constructor.

Example skeleton:

```csharp
using LaptopInspector.Core.Diagnostics;
using LaptopInspector.Core.Models;

public sealed class NfcReaderModule : IDiagnosticModule
{
    public string Id => "connectivity.nfc";
    public string Title => "NFC Reader";
    public string Description => "Checks for an NFC controller.";
    public string Category => "Connectivity";
    public int Order => 50;
    public bool RequiresAdministrator => false;

    public Task<DiagnosticResult> RunAsync(
        DiagnosticContext context, IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // ...detect hardware, return a DiagnosticResult...
        return Task.FromResult(new DiagnosticResult
        {
            ModuleId = Id, ModuleTitle = Title,
            Status = DiagnosticStatus.Passed, Summary = "NFC controller present.",
        });
    }
}
```

No changes to the main application are required — the module appears automatically
on the Diagnostics page.
