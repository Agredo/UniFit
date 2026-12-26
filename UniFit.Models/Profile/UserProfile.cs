using AgredoApplication.SportScience.Profiles;

namespace UniFit.Models.Profile;

/// <summary>What the user told about themselves. Everything is optional and stays on the device.</summary>
public sealed class UserProfile : IEntity
{
    public const int DefaultWeeklyTarget = 3;

    /// <summary>There is exactly one profile.</summary>
    public static readonly Guid SingleId = new("5b0f3c1e-6c55-4a53-9d0a-3f1f7a1f0001");

    public Guid Id { get; set; } = SingleId;
    public int? BirthYear { get; set; }
    public Sex? Sex { get; set; }
    public double? HeightCm { get; set; }
    public int? RestingHeartRate { get; set; }
    public int? MaximumHeartRate { get; set; }
    public ActivityRating? Activity { get; set; }

    /// <summary>Endurance activity outside the app in minutes per week, at moderate intensity.</summary>
    public int? OtherEnduranceMinutes { get; set; }

    /// <summary>Training days per week the user aims for.</summary>
    public int WeeklyTarget { get; set; } = DefaultWeeklyTarget;
}

/// <summary>Body weight on one day.</summary>
public sealed class WeightEntry : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public int Day { get; set; }
    public double Kilograms { get; set; }
}
