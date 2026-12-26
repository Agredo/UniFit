namespace AgredoApplication.SportScience.Load;

/// <summary>Session RPE method of Foster et al. (2001): perceived exertion times minutes.</summary>
public static class SessionLoad
{
    public const double MaximumExertion = 10;

    /// <param name="exertion">How hard the whole session felt, 0 to 10.</param>
    /// <param name="duration">Length of the session.</param>
    public static double Of(double exertion, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(exertion);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(exertion, MaximumExertion);
        return exertion * duration.TotalMinutes;
    }
}
