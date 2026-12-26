namespace AgredoApplication.SportScience.Energy;

public static class ActivityEnergy
{
    private const double OxygenPerMet = 3.5;

    /// <summary>
    /// Energy of an activity in kcal, including what the body would have used at rest. Uses the common
    /// conversion of 1 MET = 3.5 ml oxygen per kg and minute and 5 kcal per litre of oxygen.
    /// </summary>
    public static double Kilocalories(double met, double weightKg, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(met);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightKg);
        return met * OxygenPerMet * weightKg / 200 * duration.TotalMinutes;
    }
}
