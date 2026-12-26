using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;

namespace UniFit.Services.Localization;

public sealed record WeekdayText(DayOfWeek Day, string ShortName, string Name);

/// <summary>Turns domain values into the texts the pages show.</summary>
public interface IDisplayTextService
{
    string Amount(int amount, MeasureUnit unit);
    string Muscles(IEnumerable<Muscle> muscles);
    string Category(ExerciseCategory category);
    string Category(PlanCategory category);
    string Level(int level);
    string DayTitle(DayKind kind);
    string DayHint(DayKind kind);
    string Prescription(Prescription prescription);
    string Forecast(GoalForecast forecast);
    string Clock(int seconds);

    /// <summary>What an amount of this exercise counts, for example "repetitions per side".</summary>
    string UnitName(Exercise exercise);

    /// <summary>The week in the order that is usual for the language.</summary>
    IReadOnlyList<WeekdayText> Weekdays();
}
