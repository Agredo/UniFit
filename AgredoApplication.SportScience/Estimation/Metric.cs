namespace AgredoApplication.SportScience.Estimation;

/// <summary>Something that can be estimated. A plain value instead of an enum, so other packages can add their own.</summary>
public readonly record struct Metric(string Id, string Unit);

public static class Metrics
{
    public static readonly Metric RestingEnergy = new("resting-energy", "kcal/d");
    public static readonly Metric MaximumHeartRate = new("maximum-heart-rate", "bpm");
    public static readonly Metric Vo2Max = new("vo2max", "ml/kg/min");
}
