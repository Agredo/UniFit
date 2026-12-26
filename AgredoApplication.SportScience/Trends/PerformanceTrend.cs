namespace AgredoApplication.SportScience.Trends;

/// <param name="Day">Any day count, for example <see cref="DateOnly.DayNumber"/>.</param>
/// <param name="Value">Measured performance, larger than zero.</param>
public readonly record struct PerformancePoint(int Day, double Value);

/// <summary>
/// Exponential trend through measured results, with an 80 % confidence interval for the growth.
/// Needs no assumption about how fast people improve, only enough measurements.
/// </summary>
public sealed class PerformanceTrend
{
    private const int MinimumPoints = 4;
    private const int MinimumDays = 21;
    private const double DaysPerWeek = 7;

    /// <summary>Two-sided 80 % quantiles of Student's t for 1 to 10 degrees of freedom.</summary>
    private static readonly double[] StudentT = [3.078, 1.886, 1.638, 1.533, 1.476, 1.440, 1.415, 1.397, 1.383, 1.372];

    private const double NormalQuantile = 1.282;

    private readonly double slope;
    private readonly double margin;

    private PerformanceTrend(double slope, double margin, double current)
    {
        this.slope = slope;
        this.margin = margin;
        Current = current;
    }

    /// <summary>Level of the trend line on the last measured day.</summary>
    public double Current { get; }

    /// <summary>Growth per week, for example 0.05 for 5 %.</summary>
    public double WeeklyGrowth => Math.Exp(slope) - 1;

    /// <summary>True when even the careful end of the interval shows progress.</summary>
    public bool IsReliablyRising => slope - margin > 0;

    /// <returns>Null when there are too few measurements or they are too close together.</returns>
    public static PerformanceTrend? Fit(IEnumerable<PerformancePoint> measurements)
    {
        var points = measurements.Where(point => point.Value > 0).OrderBy(point => point.Day).ToList();
        if (points.Count < MinimumPoints || points[^1].Day - points[0].Day < MinimumDays)
        {
            return null;
        }

        var x = points.Select(point => (point.Day - points[0].Day) / DaysPerWeek).ToArray();
        var y = points.Select(point => Math.Log(point.Value)).ToArray();
        var meanX = x.Average();
        var meanY = y.Average();
        var sumXx = x.Sum(value => (value - meanX) * (value - meanX));
        var slope = x.Zip(y, (a, b) => (a - meanX) * (b - meanY)).Sum() / sumXx;
        var intercept = meanY - (slope * meanX);

        var freedom = points.Count - 2;
        var residuals = x.Zip(y, (a, b) => b - (intercept + (slope * a))).Sum(error => error * error);
        var standardError = Math.Sqrt(residuals / freedom / sumXx);
        var quantile = freedom <= StudentT.Length ? StudentT[freedom - 1] : NormalQuantile;

        return new PerformanceTrend(slope, quantile * standardError, Math.Exp(intercept + (slope * x[^1])));
    }

    /// <summary>Weeks until the target, from the fast to the slow end of the interval.</summary>
    /// <returns>Null when the measurements do not show reliable progress.</returns>
    public (double Fast, double Slow)? WeeksUntil(double target)
    {
        if (!IsReliablyRising)
        {
            return null;
        }

        var distance = Math.Log(target / Current);
        return distance <= 0 ? (0, 0) : (distance / (slope + margin), distance / (slope - margin));
    }
}
