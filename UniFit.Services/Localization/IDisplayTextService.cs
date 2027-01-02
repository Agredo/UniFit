using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Services.Training;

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

    /// <summary>A weight to choose from, with the plates that belong on each side.</summary>
    string WeightWithPlates(LoadOption option, LoadKind load);

    /// <summary>The bar with its plates and how its weight comes about. Null for fixed weights.</summary>
    BarPicture? Bar(LoadOption option);

    string Load(LoadKind load);

    /// <summary>Everything an exercise needs, or an empty text.</summary>
    string Needs(IEnumerable<Exercise> exercises);

    string Muscles(IEnumerable<Muscle> muscles);
    string Region(BodyRegion region);
    string Category(ExerciseCategory category);
    string Category(PlanCategory category);
    string Level(int level);
    string Forecast(GoalForecast forecast);
    string Clock(int seconds);

    /// <summary>Sets, amount and weight in short, for example "3 × 8 with 2 × 10 kg", or that it gets measured.</summary>
    string Target(ExerciseTarget target);

    /// <summary>The same for sets that were done. Different sets are listed one by one.</summary>
    string Performed(IReadOnlyList<int> amounts, double? kilograms, Exercise exercise);

    /// <summary>What an amount of this exercise counts, for example "repetitions per side".</summary>
    string UnitName(Exercise exercise);

    /// <summary>The week in the order that is usual for the language.</summary>
    IReadOnlyList<WeekdayText> Weekdays();
}
