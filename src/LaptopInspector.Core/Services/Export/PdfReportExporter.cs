using LaptopInspector.Core.Abstractions;
using LaptopInspector.Core.Models;
using LaptopInspector.Core.Services.Formatting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace LaptopInspector.Core.Services.Export;

/// <summary>Produces a professional, multi-section PDF inspection report via QuestPDF.</summary>
public sealed class PdfReportExporter : IReportExporter
{
    static PdfReportExporter() => QuestPDF.Settings.License = LicenseType.Community;

    public ReportFormat Format => ReportFormat.Pdf;
    public string FileExtension => ".pdf";

    public Task ExportAsync(
        InspectionReport report,
        string destinationPath,
        CancellationToken cancellationToken = default)
        => Task.Run(() => Build(report).GeneratePdf(destinationPath), cancellationToken);

    private static Document Build(InspectionReport report) => Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(t => t.FontSize(9.5f).FontColor("#1f2933"));

            page.Header().Element(c => ComposeHeader(c, report));
            page.Content().Element(c => ComposeContent(c, report));
            page.Footer().AlignCenter().Text(t =>
            {
                t.Span("Laptop Inspector • Generated ")
                    .FontColor(Colors.Grey.Medium);
                t.Span(report.GeneratedAt.ToString("f")).FontColor(Colors.Grey.Medium);
                t.Span("   •   Page ").FontColor(Colors.Grey.Medium);
                t.CurrentPageNumber().FontColor(Colors.Grey.Medium);
                t.Span(" / ").FontColor(Colors.Grey.Medium);
                t.TotalPages().FontColor(Colors.Grey.Medium);
            });
        });
    });

    private static void ComposeHeader(IContainer container, InspectionReport report)
    {
        container.Row(row =>
        {
            row.RelativeItem().Column(col =>
            {
                col.Item().Text("Laptop Inspection Report").FontSize(20).Bold().FontColor("#0b6bcb");
                col.Item().Text($"{report.System.Manufacturer} {report.System.Model}")
                    .FontSize(12).SemiBold();
                col.Item().Text($"Serial: {report.System.SerialNumber}").FontColor(Colors.Grey.Darken1);
            });

            row.ConstantItem(150).AlignRight().Column(col =>
            {
                var health = report.Health;
                col.Item().AlignRight().Text($"{health.Overall:0}/100")
                    .FontSize(26).Bold().FontColor(RatingColor(health.Rating));
                col.Item().AlignRight().Text(RatingText(health.Rating))
                    .FontSize(12).SemiBold().FontColor(RatingColor(health.Rating));
            });
        });
    }

    private static void ComposeContent(IContainer container, InspectionReport report)
    {
        container.PaddingVertical(10).Column(col =>
        {
            col.Spacing(14);

            var sys = report.System;
            col.Item().Element(c => Section(c, "System", new[]
            {
                ("Manufacturer", sys.Manufacturer),
                ("Model", sys.Model),
                ("System Type", sys.SystemType),
                ("BIOS Version", sys.Bios.Version),
                ("BIOS Date", sys.Bios.ReleaseDate?.ToString("d") ?? "Unknown"),
                ("Secure Boot", Yes(sys.Bios.SecureBootEnabled)),
                ("TPM", sys.Bios.TpmVersion),
                ("Virtualization", Yes(sys.Bios.VirtualizationEnabled)),
            }));

            col.Item().Element(c => Section(c, "Windows", new[]
            {
                ("Edition", sys.Windows.Edition),
                ("Version / Build", $"{sys.Windows.Version} ({sys.Windows.Build})"),
                ("Architecture", sys.Windows.Architecture),
                ("Install Date", sys.Windows.InstallDate?.ToString("d") ?? "Unknown"),
                ("Uptime", HumanReadable.Duration(sys.Windows.Uptime)),
                ("Activation", sys.Windows.Activation.ToString()),
            }));

            col.Item().Element(c => Section(c, "Processor", new[]
            {
                ("Model", sys.Cpu.Name),
                ("Generation", sys.Cpu.Generation),
                ("Cores / Threads", $"{sys.Cpu.CoreCount} / {sys.Cpu.ThreadCount}"),
                ("Max Clock", sys.Cpu.MaxClockMhz > 0 ? $"{sys.Cpu.MaxClockMhz} MHz" : "Unknown"),
                ("L3 Cache", sys.Cpu.L3CacheKb > 0 ? $"{sys.Cpu.L3CacheKb / 1024.0:0.#} MB" : "Unknown"),
            }));

            col.Item().Element(c => Section(c, "Memory", new[]
            {
                ("Installed", HumanReadable.Bytes(sys.Memory.TotalBytes)),
                ("Slots", $"{sys.Memory.SlotsUsed} used / {sys.Memory.SlotsTotal} total"),
                ("Type", sys.Memory.Modules.FirstOrDefault()?.MemoryType ?? "Unknown"),
                ("Speed", sys.Memory.Modules.FirstOrDefault() is { SpeedMhz: > 0 } m ? $"{m.SpeedMhz} MHz" : "Unknown"),
            }));

            if (report.Battery.IsPresent)
            {
                col.Item().Element(c => Section(c, "Battery", new[]
                {
                    ("Health", $"{report.Battery.HealthPercent:0.#}%"),
                    ("Wear Level", $"{report.Battery.WearLevelPercent:0.#}%"),
                    ("Cycle Count", report.Battery.CycleCount.ToString()),
                    ("Design Capacity", HumanReadable.MilliwattHours(report.Battery.DesignCapacityMwh)),
                    ("Full Charge Capacity", HumanReadable.MilliwattHours(report.Battery.FullChargeCapacityMwh)),
                    ("Current Charge", $"{report.Battery.CurrentChargePercent}%"),
                }));
            }

            if (report.Storage.Count > 0)
            {
                col.Item().Element(c => StorageTable(c, report.Storage));
            }

            col.Item().Element(c => HealthBreakdown(c, report.Health));

            var failed = report.FailedDiagnostics.ToList();
            if (failed.Count > 0)
            {
                col.Item().Element(c => Section(c, "Failed / Warning Tests",
                    failed.Select(f => (f.ModuleTitle, $"{f.Status}: {f.Summary}")).ToArray()));
            }

            if (report.Checklist.Count > 0)
            {
                col.Item().Element(c => Section(c, "Manual Checklist",
                    report.Checklist.Select(i => (i.Title, i.Rating.ToString())).ToArray()));
            }

            col.Item().Element(c => Recommendations(c, report));
        });
    }

    private static void Section(IContainer container, string title, (string Key, string Value)[] rows)
    {
        container.Column(col =>
        {
            col.Item().PaddingBottom(4).Text(title).FontSize(13).Bold().FontColor("#0b6bcb");
            col.Item().Border(0.5f).BorderColor(Colors.Grey.Lighten2).Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(2);
                    c.RelativeColumn(3);
                });

                var index = 0;
                foreach (var (key, value) in rows)
                {
                    var bg = index++ % 2 == 0 ? Colors.Grey.Lighten4 : Colors.White;
                    table.Cell().Background(bg).Padding(5).Text(key).SemiBold();
                    table.Cell().Background(bg).Padding(5).Text(value);
                }
            });
        });
    }

    private static void StorageTable(IContainer container, IReadOnlyList<StorageDevice> drives)
    {
        container.Column(col =>
        {
            col.Item().PaddingBottom(4).Text("Storage").FontSize(13).Bold().FontColor("#0b6bcb");
            col.Item().Table(table =>
            {
                table.ColumnsDefinition(c =>
                {
                    c.RelativeColumn(3);
                    c.RelativeColumn(1.4f);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1);
                    c.RelativeColumn(1.2f);
                });

                foreach (var h in new[] { "Model", "Capacity", "Bus", "SMART", "Power-On" })
                {
                    table.Cell().Background("#0b6bcb").Padding(4).Text(h).FontColor(Colors.White).SemiBold();
                }

                foreach (var d in drives)
                {
                    table.Cell().Padding(4).Text(d.Model);
                    table.Cell().Padding(4).Text(HumanReadable.Bytes(d.CapacityBytes));
                    table.Cell().Padding(4).Text(d.Interface);
                    table.Cell().Padding(4).Text(d.SmartStatus.ToString());
                    table.Cell().Padding(4).Text(d.PowerOnHours is { } h ? $"{h} h" : "—");
                }
            });
        });
    }

    private static void HealthBreakdown(IContainer container, HealthScore health)
    {
        container.Column(col =>
        {
            col.Item().PaddingBottom(4).Text("Health Score Breakdown").FontSize(13).Bold().FontColor("#0b6bcb");
            foreach (var comp in health.Components)
            {
                col.Item().PaddingVertical(2).Row(row =>
                {
                    row.ConstantItem(130).Text(comp.Name).SemiBold();
                    // Fixed 220pt track; the coloured fill is left-anchored, the grey
                    // remainder shows via right padding (bounded to the track width).
                    const float track = 220f;
                    var empty = (float)Math.Clamp((100 - comp.Score) / 100.0 * track, 0, track);
                    row.ConstantItem(track).AlignMiddle().Height(10).Background(Colors.Grey.Lighten3)
                        .PaddingRight(empty).Background(BarColor(comp.Score));
                    row.ConstantItem(50).AlignRight().Text($"{comp.Score:0}/100");
                });
                col.Item().PaddingBottom(3).Text(comp.Detail).FontSize(8).FontColor(Colors.Grey.Darken1);
            }
        });
    }

    private static void Recommendations(IContainer container, InspectionReport report)
    {
        var tips = BuildRecommendations(report);
        container.Column(col =>
        {
            col.Item().PaddingBottom(4).Text("Recommendations").FontSize(13).Bold().FontColor("#0b6bcb");
            foreach (var tip in tips)
            {
                col.Item().Row(row =>
                {
                    row.ConstantItem(12).Text("•").Bold();
                    row.RelativeItem().Text(tip);
                });
            }
        });
    }

    private static IEnumerable<string> BuildRecommendations(InspectionReport report)
    {
        var tips = new List<string>();
        if (report.Battery is { IsPresent: true } b)
        {
            if (b.HealthPercent < 70) tips.Add($"Battery health is {b.HealthPercent:0.#}% — consider a replacement (negotiate price).");
            if (b.CycleCount > 800) tips.Add($"High battery cycle count ({b.CycleCount}).");
        }

        foreach (var d in report.Storage.Where(d => d.SmartStatus is SmartStatus.Warning or SmartStatus.Failing))
        {
            tips.Add($"Drive '{d.Model}' reports SMART status {d.SmartStatus} — back up and verify.");
        }

        if (report.System.Windows.Activation != ActivationStatus.Licensed)
        {
            tips.Add("Windows is not fully activated — confirm licensing before purchase.");
        }

        var problemDevices = report.DeviceIssues.Count(d => d.HasProblem);
        if (problemDevices > 0) tips.Add($"{problemDevices} device(s) have driver/hardware issues in Device Manager.");

        if (tips.Count == 0) tips.Add("No major issues detected. The machine appears to be in good condition.");
        return tips;
    }

    private static string Yes(bool? value) => value is null ? "Unknown" : value.Value ? "Enabled" : "Disabled";

    private static string RatingText(HealthRating rating) => rating switch
    {
        HealthRating.Excellent => "Excellent",
        HealthRating.VeryGood => "Very Good",
        HealthRating.Good => "Good",
        HealthRating.Fair => "Fair",
        _ => "Poor",
    };

    private static string RatingColor(HealthRating rating) => rating switch
    {
        HealthRating.Excellent => "#16a34a",
        HealthRating.VeryGood => "#65a30d",
        HealthRating.Good => "#ca8a04",
        HealthRating.Fair => "#ea580c",
        _ => "#dc2626",
    };

    private static string BarColor(double score) => score switch
    {
        >= 75 => "#16a34a",
        >= 50 => "#ca8a04",
        _ => "#dc2626",
    };
}
