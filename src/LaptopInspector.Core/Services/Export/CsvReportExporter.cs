using System.Globalization;
using System.Text;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Formatting;

namespace LaptopInspector.Core.Services.Export;

/// <summary>
/// Flattens the report into a simple "Section,Field,Value" CSV — convenient for
/// spreadsheets and quick diffing across machines.
/// </summary>
public sealed class CsvReportExporter : IReportExporter
{
    public ReportFormat Format => ReportFormat.Csv;
    public string FileExtension => ".csv";

    public async Task ExportAsync(
        InspectionReport report,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Section,Field,Value");

        void Row(string section, string field, string? value) =>
            sb.AppendLine($"{Escape(section)},{Escape(field)},{Escape(value ?? string.Empty)}");

        var sys = report.System;
        Row("System", "Manufacturer", sys.Manufacturer);
        Row("System", "Model", sys.Model);
        Row("System", "Serial Number", sys.SerialNumber);
        Row("System", "BIOS Version", sys.Bios.Version);
        Row("System", "Secure Boot", sys.Bios.SecureBootEnabled?.ToString());
        Row("System", "TPM", sys.Bios.TpmVersion);
        Row("Windows", "Edition", sys.Windows.Edition);
        Row("Windows", "Build", sys.Windows.Build);
        Row("Windows", "Activation", sys.Windows.Activation.ToString());
        Row("CPU", "Model", sys.Cpu.Name);
        Row("CPU", "Generation", sys.Cpu.Generation);
        Row("CPU", "Cores/Threads", $"{sys.Cpu.CoreCount}/{sys.Cpu.ThreadCount}");
        Row("Memory", "Total", HumanReadable.Bytes(sys.Memory.TotalBytes));
        Row("Memory", "Slots", $"{sys.Memory.SlotsUsed}/{sys.Memory.SlotsTotal}");

        foreach (var g in sys.Gpus)
        {
            Row("GPU", g.Name, g.CurrentResolution);
        }

        Row("Battery", "Health %", report.Battery.HealthPercent.ToString(CultureInfo.InvariantCulture));
        Row("Battery", "Cycle Count", report.Battery.CycleCount.ToString(CultureInfo.InvariantCulture));
        Row("Battery", "Design Capacity", HumanReadable.MilliwattHours(report.Battery.DesignCapacityMwh));
        Row("Battery", "Full Charge Capacity", HumanReadable.MilliwattHours(report.Battery.FullChargeCapacityMwh));

        foreach (var d in report.Storage)
        {
            Row("Storage", d.Model, $"{HumanReadable.Bytes(d.CapacityBytes)} / {d.Interface} / SMART {d.SmartStatus}");
        }

        foreach (var d in report.Diagnostics)
        {
            Row("Diagnostic", d.ModuleTitle, $"{d.Status}: {d.Summary}");
        }

        foreach (var c in report.Checklist)
        {
            Row("Checklist", c.Title, c.Rating.ToString());
        }

        Row("Health", "Overall Score", report.Health.Overall.ToString(CultureInfo.InvariantCulture));
        Row("Health", "Rating", report.Health.Rating.ToString());

        await File.WriteAllTextAsync(destinationPath, sb.ToString(), Encoding.UTF8, cancellationToken)
            .ConfigureAwait(false);
    }

    private static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
