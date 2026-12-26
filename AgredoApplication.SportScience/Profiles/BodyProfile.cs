namespace AgredoApplication.SportScience.Profiles;

/// <summary>Biological sex as the equations use it. They were only developed for these two groups.</summary>
public enum Sex
{
    Female,
    Male,
}

/// <summary>
/// The activity rating of Jackson et al. (1990) for the last month, 0 to 7. The numbers enter the
/// equation directly, so they must not change.
/// </summary>
public enum ActivityRating
{
    AvoidsActivity = 0,
    WalksForPleasure = 1,
    ModerateUpToOneHour = 2,
    ModerateOverOneHour = 3,
    VigorousUnderHalfHour = 4,
    VigorousUpToOneHour = 5,
    VigorousUpToThreeHours = 6,
    VigorousOverThreeHours = 7,
}

public enum ProfileField
{
    Age,
    Sex,
    Height,
    Weight,
    RestingHeartRate,
    MaximumHeartRate,
    Activity,
}

/// <summary>What is known about a person. Every value is optional.</summary>
public sealed record BodyProfile
{
    private const int AdultAge = 18;

    public int? Age { get; init; }
    public Sex? Sex { get; init; }
    public double? HeightCm { get; init; }
    public double? WeightKg { get; init; }
    public int? RestingHeartRate { get; init; }

    /// <summary>A measured value, not one from a formula.</summary>
    public int? MaximumHeartRate { get; init; }

    public ActivityRating? Activity { get; init; }

    /// <summary>False only when the age is known to be below 18. The equations were made for adults.</summary>
    public bool MayBeAdult => Age is null or >= AdultAge;

    public double? BodyMassIndex => WeightKg / (HeightCm / 100 * (HeightCm / 100));

    public bool Has(ProfileField field) => field switch
    {
        ProfileField.Age => Age is not null,
        ProfileField.Sex => Sex is not null,
        ProfileField.Height => HeightCm is not null,
        ProfileField.Weight => WeightKg is not null,
        ProfileField.RestingHeartRate => RestingHeartRate is not null,
        ProfileField.MaximumHeartRate => MaximumHeartRate is not null,
        ProfileField.Activity => Activity is not null,
        _ => false,
    };
}
