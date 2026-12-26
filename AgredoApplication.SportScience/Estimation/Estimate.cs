using AgredoApplication.SportScience.Evidence;
using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation;

/// <param name="Value">The estimate in the unit of the metric.</param>
/// <param name="StandardError">Typical error as published, or null when the source does not state one.</param>
/// <param name="MethodId">Id of the estimator that was used.</param>
/// <param name="Source">Where the method comes from; null for a value the person measured.</param>
public sealed record Estimate(double Value, double? StandardError, string MethodId, Citation? Source);

/// <summary>Either an estimate, or the fields that are missing for one.</summary>
public sealed record MetricResult(Metric Metric, Estimate? Estimate, IReadOnlyList<ProfileField> MissingFields);
