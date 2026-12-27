using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;

namespace UniFit.Services.Localization;

public sealed record WeekdayText(DayOfWeek Day, string ShortName, string Name);

/// <summary>Turns domain values into the texts the pages show.</summary>
public interface IDisplayTextService
{
    string Amount(int amount, MeasureUnit unit);

    /// <summary>An amount that says "per side" where that is meant.</summary>
    string Amount(int amount, Exercise exercise);
    string Kilograms(double kilograms);

    /// <summary>A weight the way it is held, for example "2 × 10 kg".</summary>
    string Weight(double kilograms, LoadKind load);

    string AmountWithWeight(int amount, MeasureUnit unit, double? kilograms, LoadKind load);

    /// <summary>What to put on each end of the bar. Empty when there is nothing to load.</summary>
    string Plates(LoadOption option);

    string Load(LoadKind load);

    /// <summary>Everything an exercise needs, or an empty text.</summary>
    string Needs(IEnumerable<Exercise> exercises);

    string Muscles(IEnumerable<Muscle> muscles);
    string Category(ExerciseCategory category);
    string Category(PlanCategory category);
    string Level(int level);
    string DayTitle(DayKind kind);
    string DayHint(DayKind kind);
    string Prescription(Prescription prescription, Exercise exercise);
    string Forecast(GoalForecast forecast);
    string Clock(int seconds);

    /// <summary>What an amount of this exercise counts, for example "repetitions per side".</summary>
    string UnitName(Exercise exercise);

    /// <summary>The week in the order that is usual for the language.</summary>
    IReadOnlyList<WeekdayText> Weekdays();
}
