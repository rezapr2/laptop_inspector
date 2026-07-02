using System.Collections.ObjectModel;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Infrastructure;

/// <summary>
/// Cross-page state for a single inspection: the manual checklist and the
/// results of any diagnostic modules the user has run. Shared as a singleton so
/// the Report page can assemble everything the user collected.
/// </summary>
public interface IInspectionSession
{
    ObservableCollection<ChecklistItem> Checklist { get; }

    /// <summary>Latest result per diagnostic module id.</summary>
    IReadOnlyDictionary<string, DiagnosticResult> DiagnosticResults { get; }

    string InspectorName { get; set; }
    string? PhotoPath { get; set; }

    void RecordResult(DiagnosticResult result);
}
