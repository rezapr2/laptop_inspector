using System.Diagnostics;
using LaptopInspector.Core.Models;
using Microsoft.Extensions.Logging;

namespace LaptopInspector.Core.Diagnostics.Modules;

/// <summary>
/// Short multi-threaded CPU stress test. Saturates every logical core with a
/// floating-point workload for a fixed duration, then compares CPU temperature
/// before/after to surface obvious thermal-throttling behaviour.
/// </summary>
public sealed class CpuStressModule : DiagnosticModuleBase
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(8);

    public CpuStressModule(ILogger<CpuStressModule> logger) : base(logger) { }

    public override string Id => "cpu.stress";
    public override string Title => "CPU Stress Test";
    public override string Description => "8-second all-core load with a throughput score and thermal check.";
    public override string Category => "Processor";
    public override int Order => 20;

    protected override async Task<DiagnosticResult> ExecuteAsync(
        DiagnosticContext context, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var idleTemp = PeakCpuTemp(context);
        var threads = Environment.ProcessorCount;
        long totalIterations = 0;
        var sw = Stopwatch.StartNew();

        var tasks = Enumerable.Range(0, threads).Select(_ => Task.Run(() =>
        {
            long local = 0;
            double acc = 0;
            while (sw.Elapsed < Duration && !cancellationToken.IsCancellationRequested)
            {
                // Non-trivial FP work the JIT can't elide.
                for (var i = 0; i < 100_000; i++)
                {
                    acc += Math.Sqrt(i * 1.0001 + acc);
                }

                local += 100_000;
                progress?.Report(Math.Min(0.99, sw.Elapsed / Duration));
            }

            Interlocked.Add(ref totalIterations, local);
            return acc; // Returned so the loop isn't optimised away.
        }, cancellationToken)).ToArray();

        await Task.WhenAll(tasks).ConfigureAwait(false);
        sw.Stop();

        var loadTemp = PeakCpuTemp(context);
        var mops = totalIterations / sw.Elapsed.TotalSeconds / 1_000_000.0;

        var details = new Dictionary<string, string>
        {
            ["Threads"] = threads.ToString(),
            ["Throughput"] = $"{mops:0.#} M ops/s",
            ["Duration"] = $"{sw.Elapsed.TotalSeconds:0.#} s",
            ["Idle Temp"] = idleTemp is { } it ? $"{it:0.#} °C" : "n/a",
            ["Load Temp"] = loadTemp is { } lt ? $"{lt:0.#} °C" : "n/a",
        };

        var status = loadTemp >= 95 ? DiagnosticStatus.Warning : DiagnosticStatus.Passed;
        var summary = $"{mops:0.#} M ops/s across {threads} threads" +
            (loadTemp is { } t ? $", peaked at {t:0.#} °C." : ".");

        return Result(status, summary, details);
    }

    private static double? PeakCpuTemp(DiagnosticContext context)
    {
        var temps = context.Sensors.ReadTemperatures()
            .Where(t => t.HardwareName.Contains("CPU", StringComparison.OrdinalIgnoreCase))
            .Select(t => t.Value)
            .ToList();
        return temps.Count > 0 ? temps.Max() : null;
    }
}
