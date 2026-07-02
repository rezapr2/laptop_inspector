using System.Text.Json;
using System.Text.Json.Serialization;
using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Services.Export;

/// <summary>Serialises the full report to indented JSON.</summary>
public sealed class JsonReportExporter : IReportExporter
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public ReportFormat Format => ReportFormat.Json;
    public string FileExtension => ".json";

    public async Task ExportAsync(
        InspectionReport report,
        string destinationPath,
        CancellationToken cancellationToken = default)
    {
        await using var stream = File.Create(destinationPath);
        await JsonSerializer.SerializeAsync(stream, report, Options, cancellationToken)
            .ConfigureAwait(false);
    }
}
