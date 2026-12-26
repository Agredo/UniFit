namespace AgredoApplication.SportScience.Guidelines;

/// <summary>What someone did in a week.</summary>
/// <param name="ModerateMinutes">Endurance activity from 3 to below 6 MET.</param>
/// <param name="VigorousMinutes">Endurance activity from 6 MET.</param>
/// <param name="StrengthDays">Days with muscle-strengthening activity.</param>
public sealed record ActivityWeek(double ModerateMinutes, double VigorousMinutes, int StrengthDays);

public sealed record GuidelineProgress(double EquivalentMinutes, double EnduranceShare, double StrengthShare)
{
    public bool IsMet => EnduranceShare >= 1 && StrengthShare >= 1;
}

/// <summary>WHO 2020 for adults: 150 moderate or 75 vigorous minutes, or a mix, and strength training on two days.</summary>
public static class WhoGuideline
{
    public const int EnduranceMinutes = 150;
    public const int StrengthDays = 2;
    public const double ModerateFromMet = 3;
    public const double VigorousFromMet = 6;

    private const double VigorousWeight = 2;

    public static GuidelineProgress Assess(ActivityWeek week)
    {
        var minutes = week.ModerateMinutes + (VigorousWeight * week.VigorousMinutes);
        return new GuidelineProgress(minutes, minutes / EnduranceMinutes, week.StrengthDays / (double)StrengthDays);
    }
}
