using AgredoApplication.SportScience.Evidence;
using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation.Methods;

/// <summary>Mifflin-St Jeor equation. Developed with 498 healthy people aged 19 to 78.</summary>
public sealed class MifflinRestingEnergy : IProfileEstimator
{
    private const int MinimumAge = 19;
    private const int MaximumAge = 78;

    public Metric Metric => Metrics.RestingEnergy;
    public string MethodId => "mifflin";
    public int Priority => 100;

    public IReadOnlyCollection<ProfileField> RequiredFields { get; } =
        [ProfileField.Weight, ProfileField.Height, ProfileField.Age, ProfileField.Sex];

    public bool IsSuitableFor(BodyProfile profile) => profile.Age is null or (>= MinimumAge and <= MaximumAge);

    public Estimate Calculate(BodyProfile profile)
    {
        var offset = profile.Sex == Sex.Male ? 5 : -161;
        var value = (10 * profile.WeightKg!.Value) + (6.25 * profile.HeightCm!.Value) - (5 * profile.Age!.Value) + offset;
        return new Estimate(value, null, MethodId, References.Mifflin1990);
    }
}

/// <summary>Rougher equation from the same study that only needs the weight.</summary>
public sealed class WeightOnlyRestingEnergy : IProfileEstimator
{
    public Metric Metric => Metrics.RestingEnergy;
    public string MethodId => "mifflin-weight";
    public int Priority => 10;
    public IReadOnlyCollection<ProfileField> RequiredFields { get; } = [ProfileField.Weight];

    public bool IsSuitableFor(BodyProfile profile) => profile.MayBeAdult;

    public Estimate Calculate(BodyProfile profile) =>
        new((15.1 * profile.WeightKg!.Value) + 371, null, MethodId, References.Mifflin1990);
}
