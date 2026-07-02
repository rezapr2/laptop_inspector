using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics;

/// <summary>
/// Convenience base class that handles the boilerplate around a module run:
/// timing, progress bookkeeping, cancellation and exception-to-result mapping.
/// Concrete modules only override <see cref="ExecuteAsync"/>.
/// </summary>
public abstract class DiagnosticModuleBase : IDiagnosticModule
{
    protected DiagnosticModuleBase(ILogger logger) => Logger = logger;

    protected ILogger Logger { get; }

    public abstract string Id { get; }
    public abstract string Title { get; }
    public virtual string Description => string.Empty;
    public virtual string Category => "General";
    public virtual int Order => 100;
    public virtual bool RequiresAdministrator => false;

    public async Task<DiagnosticResult> RunAsync(
        DiagnosticContext context,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        progress?.Report(0);
        try
        {
            if (RequiresAdministrator && !context.IsElevated)
            {
                Logger.LogWarning("Module {ModuleId} skipped: administrator rights required.", Id);
                return DiagnosticResult.Skipped(Id, Title, "Requires administrator privileges.");
            }

            var result = await ExecuteAsync(context, progress, cancellationToken)
                .ConfigureAwait(false);
            progress?.Report(1);
            return result;
        }
        catch (OperationCanceledException)
        {
            Logger.LogInformation("Module {ModuleId} was cancelled.", Id);
            return new DiagnosticResult
            {
                ModuleId = Id,
                ModuleTitle = Title,
                Status = DiagnosticStatus.Skipped,
                Summary = "Cancelled by user.",
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Module {ModuleId} failed.", Id);
            return new DiagnosticResult
            {
                ModuleId = Id,
                ModuleTitle = Title,
                Status = DiagnosticStatus.Failed,
                Summary = $"Error: {ex.Message}",
            };
        }
    }

    /// <summary>The actual work. Exceptions are captured by <see cref="RunAsync"/>.</summary>
    protected abstract Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context,
        IProgress<double>? progress,
        CancellationToken cancellationToken);

    /// <summary>Fluent helper for building a passing/warning/failing result.</summary>
    protected DiagnosticResult Result(
        DiagnosticStatus status,
        string summary,
        IReadOnlyDictionary<string, string>? details = null) => new()
    {
        ModuleId = Id,
        ModuleTitle = Title,
        Status = status,
        Summary = summary,
        Details = details ?? new Dictionary<string, string>(),
    };
}
