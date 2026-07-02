namespace LaptopInspector.Core.Models;

/// <summary>Human-readable band the numeric score maps onto.</summary>
public enum HealthRating
{
    Poor = 0,
    Fair,
    Good,
    VeryGood,
    Excellent,
}

/// <summary>One weighted contributor to the overall score (battery, SSD, ...).</summary>
public sealed class HealthComponent
{
    public required string Name { get; init; }

    /// <summary>Normalised sub-score 0–100.</summary>
    public double Score { get; init; }

    /// <summary>Relative importance in the weighted average.</summary>
    public double Weight { get; init; } = 1.0;

    public string Detail { get; init; } = string.Empty;
}

/// <summary>Aggregate condition score for the whole machine.</summary>
public sealed class HealthScore
{
    /// <summary>Weighted overall score, 0–100.</summary>
    public double Overall { get; init; }

    public HealthRating Rating { get; init; } = HealthRating.Poor;
    public IReadOnlyList<HealthComponent> Components { get; init; } = Array.Empty<HealthComponent>();

    public static HealthRating ToRating(double score) => score switch
    {
        >= 90 => HealthRating.Excellent,
        >= 75 => HealthRating.VeryGood,
        >= 60 => HealthRating.Good,
        >= 40 => HealthRating.Fair,
        _ => HealthRating.Poor,
    };
}
