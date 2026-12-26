using AgredoApplication.SportScience.Estimation.Methods;
using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation;

/// <summary>Picks the best method per metric for what is known about a person.</summary>
public sealed class EstimationEngine(IEnumerable<IProfileEstimator> estimators)
{
    private readonly IReadOnlyList<IProfileEstimator> estimators = estimators.ToList();

    public static IReadOnlyList<IProfileEstimator> DefaultEstimators { get; } =
    [
        new MifflinRestingEnergy(),
        new WeightOnlyRestingEnergy(),
        new MeasuredMaximumHeartRate(),
        new TanakaMaximumHeartRate(),
        new HeartRateRatioVo2Max(),
        new NonExerciseVo2Max(),
    ];

    public static EstimationEngine CreateDefault() => new(DefaultEstimators);

    /// <summary>One result per metric, in the order the metrics were registered.</summary>
    public IReadOnlyList<MetricResult> Evaluate(BodyProfile profile) =>
        estimators.Select(e => e.Metric).Distinct().Select(metric => Evaluate(metric, profile)).ToList();

    public MetricResult Evaluate(Metric metric, BodyProfile profile)
    {
        var suitable = estimators
            .Where(e => e.Metric == metric && e.IsSuitableFor(profile))
            .OrderByDescending(e => e.Priority)
            .ToList();
        var ready = suitable.FirstOrDefault(e => e.RequiredFields.All(profile.Has));
        if (ready is not null)
        {
            return new MetricResult(metric, ready.Calculate(profile), []);
        }

        // Name the shortest way to a result. Suitable methods are sorted by priority; on a tie the simpler
        // one is named, for example the age instead of a measured maximum heart rate.
        var missing = suitable
            .AsEnumerable()
            .Reverse()
            .Select(e => e.RequiredFields.Where(field => !profile.Has(field)).ToList())
            .OrderBy(fields => fields.Count)
            .FirstOrDefault() ?? [];
        return new MetricResult(metric, null, missing);
    }
}
