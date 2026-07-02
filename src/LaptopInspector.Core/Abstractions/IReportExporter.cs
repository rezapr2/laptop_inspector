using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Supported export container formats.</summary>
public enum ReportFormat
{
    Pdf,
    Json,
    Csv,
}

/// <summary>
/// Serialises an <see cref="InspectionReport"/> to a file. Multiple
/// implementations are registered and selected by <see cref="Format"/>,
/// keeping the export pipeline open for extension (OCP).
/// </summary>
public interface IReportExporter
{
    ReportFormat Format { get; }

    /// <summary>Default file extension including the leading dot, e.g. ".pdf".</summary>
    string FileExtension { get; }

    Task ExportAsync(
        InspectionReport report,
        string destinationPath,
        CancellationToken cancellationToken = default);
}
