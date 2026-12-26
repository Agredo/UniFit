using UniFit.Services.Gamification;
using UniFit.Services.Localization;

namespace UniFit.Services.Presentation;

/// <summary>The weekly target, shown on the start page and in the progress.</summary>
internal static class WeekTargetText
{
    public static WeekTargetCard Of(PlayerStatus status, ILocalizationService localization) => new(
        localization.Format("Week_Target", status.DaysThisWeek, status.WeeklyTarget),
        Math.Clamp(status.DaysThisWeek / (double)status.WeeklyTarget, 0, 1),
        status.WeekStreak switch
        {
            0 => localization["Week_StreakNone"],
            1 => localization["Week_StreakOne"],
            _ => localization.Format("Week_StreakMany", status.WeekStreak),
        });
}
