using AgredoApplication.SportScience.Evidence;
using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation.Methods;

/// <summary>A measured value always beats a formula.</summary>
public sealed class MeasuredMaximumHeartRate : IProfileEstimator
{
    public Metric Metric => Metrics.MaximumHeartRate;
    public string MethodId => "measured";
    public int Priority => 1000;
    public IReadOnlyCollection<ProfileField> RequiredFields { get; } = [ProfileField.MaximumHeartRate];

    public bool IsSuitableFor(BodyProfile profile) => true;

    public Estimate Calculate(BodyProfile profile) => new(profile.MaximumHeartRate!.Value, null, MethodId, null);
}

/// <summary>208 - 0.7 x age, from a meta-analysis of 351 studies.</summary>
public sealed class TanakaMaximumHeartRate : IProfileEstimator
{
    public Metric Metric => Metrics.MaximumHeartRate;
    public string MethodId => "tanaka";
    public int Priority => 100;
    public IReadOnlyCollection<ProfileField> RequiredFields { get; } = [ProfileField.Age];

    public bool IsSuitableFor(BodyProfile profile) => profile.MayBeAdult;

    public Estimate Calculate(BodyProfile profile) => new(FromAge(profile.Age!.Value), null, MethodId, References.Tanaka2001);

    internal static double FromAge(int age) => 208 - (0.7 * age);
}
