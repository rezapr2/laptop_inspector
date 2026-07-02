using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Infrastructure;

/// <summary>Assembles a complete <see cref="InspectionReport"/> from live data + session state.</summary>
public interface IReportBuilder
{
    Task<InspectionReport> BuildAsync(CancellationToken cancellationToken = default);
}
