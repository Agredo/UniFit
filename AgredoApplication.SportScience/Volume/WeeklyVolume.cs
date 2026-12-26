namespace AgredoApplication.SportScience.Volume;

/// <summary>The three groups that Schoenfeld et al. (2017) compared.</summary>
public enum VolumeBand
{
    None,

    /// <summary>Fewer than 5 sets per week.</summary>
    Low,

    /// <summary>5 to 9 sets per week.</summary>
    Medium,

    /// <summary>10 sets per week or more.</summary>
    High,
}

public static class WeeklyVolume
{
    public const int MediumFrom = 5;
    public const int HighFrom = 10;

    public static VolumeBand BandOf(double weeklySets) => weeklySets switch
    {
        <= 0 => VolumeBand.None,
        < MediumFrom => VolumeBand.Low,
        < HighFrom => VolumeBand.Medium,
        _ => VolumeBand.High,
    };
}
