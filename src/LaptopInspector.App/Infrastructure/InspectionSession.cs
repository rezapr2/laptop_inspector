using System.Collections.ObjectModel;
using LaptopInspector.Core.Models;

namespace LaptopInspector.App.Infrastructure;

/// <inheritdoc cref="IInspectionSession" />
public sealed class InspectionSession : IInspectionSession
{
    private readonly Dictionary<string, DiagnosticResult> _results = new();

    public InspectionSession() => Checklist = new ObservableCollection<ChecklistItem>(ChecklistCatalog.CreateDefault());

    public ObservableCollection<ChecklistItem> Checklist { get; }

    public IReadOnlyDictionary<string, DiagnosticResult> DiagnosticResults => _results;

    public string InspectorName { get; set; } = string.Empty;

    public string? PhotoPath { get; set; }

    public void RecordResult(DiagnosticResult result) => _results[result.ModuleId] = result;
}
