using AgredoApplication.SportScience.Evidence;
using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation.Methods;

/// <summary>Jackson et al. (1990), BMI model. Needs no exercise test. Standard error 5.6 ml/kg/min.</summary>
public sealed class NonExerciseVo2Max : IProfileEstimator
{
    private const double StandardError = 5.6;

    public Metric Metric => Metrics.Vo2Max;
    public string MethodId => "jackson-bmi";
    public int Priority => 50;

    public IReadOnlyCollection<ProfileField> RequiredFields { get; } =
        [ProfileField.Age, ProfileField.Sex, ProfileField.Height, ProfileField.Weight, ProfileField.Activity];

    public bool IsSuitableFor(BodyProfile profile) => profile.MayBeAdult;

    public Estimate Calculate(BodyProfile profile)
    {
        var value = 56.363
            + (1.921 * (int)profile.Activity!.Value)
            - (0.381 * profile.Age!.Value)
            - (0.754 * profile.BodyMassIndex!.Value)
            + (profile.Sex == Sex.Male ? 10.987 : 0);
        return new Estimate(value, StandardError, MethodId, References.Jackson1990);
    }
}

/// <summary>
/// 15.3 x HRmax / HRrest. Only validated with well-trained men, so it is only offered to them.
/// </summary>
public sealed class HeartRateRatioVo2Max : IProfileEstimator
{
    private const double Factor = 15.3;
    private const double ErrorWithMeasuredMaximum = 2.7;
    private const double ErrorWithPredictedMaximum = 4.7;

    public Metric Metric => Metrics.Vo2Max;
    public string MethodId => "heart-rate-ratio";
    public int Priority => 80;

    public IReadOnlyCollection<ProfileField> RequiredFields { get; } = [ProfileField.RestingHeartRate, ProfileField.Age];

    public bool IsSuitableFor(BodyProfile profile) =>
        profile is { MayBeAdult: true, Sex: Sex.Male, Activity: >= ActivityRating.VigorousOverThreeHours };

    public Estimate Calculate(BodyProfile profile)
    {
        var maximum = profile.MaximumHeartRate ?? TanakaMaximumHeartRate.FromAge(profile.Age!.Value);
        return new Estimate(
            Factor * maximum / profile.RestingHeartRate!.Value,
            profile.MaximumHeartRate is null ? ErrorWithPredictedMaximum : ErrorWithMeasuredMaximum,
            MethodId,
            References.Uth2004);
    }
}
