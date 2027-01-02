using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Services.Training;

namespace UniFit.Services.Localization;

public sealed class DisplayTextService(ILocalizationService localization) : IDisplayTextService
{
    public string Amount(int amount, MeasureUnit unit) =>
        localization.Format(unit == MeasureUnit.Seconds ? "Unit_Seconds" : amount == 1 ? "Unit_Rep" : "Unit_Reps", amount);

    public string Amount(int amount, Exercise exercise) =>
        exercise.PerSide ? localization.Format("Unit_PerSide", Amount(amount, exercise.Measure)) : Amount(amount, exercise.Measure);

    public string Kilograms(double kilograms) => $"{Number(kilograms)} kg";

    public string Weight(double kilograms, LoadKind load) =>
        load == LoadKind.Pair ? $"2 × {Kilograms(kilograms)}" : Kilograms(kilograms);

    public string AmountWithWeight(int amount, MeasureUnit unit, double? kilograms, LoadKind load) =>
        kilograms is { } weight ? localization.Format("Amount_WithWeight", Amount(amount, unit), Weight(weight, load)) : Amount(amount, unit);

    public string Plates(LoadOption option) =>
        option.IsEmptyBar ? localization["Workout_EmptyBar"]
        : option.Plates.Count == 0 ? string.Empty
        : localization.Format("Workout_Plates", OneSide(option, KeepTogether));

    public string WeightWithPlates(LoadOption option, LoadKind load)
    {
        var weight = Weight(option.Kilograms, load);
        return option.IsEmptyBar ? localization.Format("Weight_EmptyBar", weight)
            : option.Plates.Count == 0 ? weight
            : localization.Format("Weight_WithPlates", weight, OneSide(option));
    }

    public BarPicture? Bar(LoadOption option)
    {
        if (option is { IsEmptyBar: false, Plates.Count: 0 })
        {
            return null;
        }

        const int sides = 2;
        var bar = Kilograms(option.Kilograms - (sides * option.Plates.Sum(plate => plate.PerSide * plate.Kilograms)));
        return new BarPicture(
            bar,
            option.Plates.Select(plate => new BarPlates(plate.Kilograms, plate.PerSide, plate.PerSide == 1 ? Number(plate.Kilograms) : $"{plate.PerSide} × {Number(plate.Kilograms)}")).ToList(),
            option.IsEmptyBar
                ? localization["Workout_EmptyBar"]
                : localization.Format(
                    "Weight_Formula",
                    KeepTogether(bar),
                    string.Join(" + ", option.Plates.Select(plate => KeepTogether($"{sides * plate.PerSide} × {Kilograms(plate.Kilograms)}"))),
                    KeepTogether(Kilograms(option.Kilograms))));
    }

    private string Number(double kilograms) => kilograms.ToString("0.##", localization.Culture);

    private string OneSide(LoadOption option, Func<string, string>? format = null) =>
        string.Join(" + ", option.Plates
            .Select(plate => plate.PerSide == 1 ? Kilograms(plate.Kilograms) : $"{plate.PerSide} × {Kilograms(plate.Kilograms)}")
            .Select(format ?? (text => text)));

    /// <summary>On a narrow screen the line breaks between the plates and not between a number and its unit.</summary>
    private static string KeepTogether(string text) => text.Replace(' ', '\u00A0');

    public string Load(LoadKind load) => localization[$"Load_{load}"];

    public string Needs(IEnumerable<Exercise> exercises)
    {
        var all = exercises.ToList();
        return string.Join(", ", all.Where(e => e.Load != LoadKind.None).Select(e => e.Load).Distinct().Order().Select(Load)
            .Concat(all.SelectMany(e => e.Needs).Distinct().Order().Select(type => localization[$"Equipment_{type}"])));
    }

    public string Muscles(IEnumerable<Muscle> muscles) =>
        string.Join(", ", muscles.Select(muscle => localization[$"Muscle_{muscle}"]));

    public string Region(BodyRegion region) => localization[$"Region_{region}"];

    public string Category(ExerciseCategory category) => localization[$"Category_{category}"];

    public string Category(PlanCategory category) => localization[$"Category_{category}"];

    public string Level(int level) => localization[$"Level_{Math.Clamp(level, 1, 3)}"];

    public string Forecast(GoalForecast forecast)
    {
        if (forecast.IsReached)
        {
            return localization["Forecast_Reached"];
        }

        if (forecast.IsUnknown)
        {
            return localization["Forecast_Unknown"];
        }

        return forecast.MinWeeks == forecast.MaxWeeks
            ? localization.Format("Forecast_Weeks", forecast.MaxWeeks)
            : localization.Format("Forecast_Range", forecast.MinWeeks, forecast.MaxWeeks);
    }

    public string Target(ExerciseTarget target)
    {
        var load = target.Kilograms is { } kilograms ? Weight(kilograms, target.Load) : null;
        if (target.IsMeasured)
        {
            return load is null
                ? localization["Target_Measured"]
                : localization.Format(target.IsOwnWeight ? "Target_OwnWeight" : "Target_MeasuredWeight", load);
        }

        if (target.IsTest)
        {
            return localization["Prescription_Test"];
        }

        return WithLoad(localization.Format("Target_Sets", target.Sets, Short(target.Amount, target.Unit, target.PerSide)), load);
    }

    public string Performed(IReadOnlyList<int> amounts, double? kilograms, Exercise exercise)
    {
        var sets = amounts.Distinct().Count() == 1
            ? localization.Format("Target_Sets", amounts.Count, Short(amounts[0], exercise.Measure, exercise.PerSide))
            : string.Join(", ", amounts.Take(amounts.Count - 1).Select(amount => amount.ToString(localization.Culture)).Append(Short(amounts[^1], exercise.Measure, exercise.PerSide)));
        return WithLoad(sets, kilograms is { } weight ? Weight(weight, exercise.Load) : null);
    }

    private string WithLoad(string text, string? load) => load is null ? text : localization.Format("Amount_WithWeight", text, load);

    private string Short(int amount, MeasureUnit unit, bool perSide)
    {
        var text = unit == MeasureUnit.Seconds ? localization.Format("Target_Seconds", amount) : amount.ToString(localization.Culture);
        return perSide ? localization.Format("Unit_PerSide", text) : text;
    }

    public string UnitName(Exercise exercise)
    {
        var unit = localization[exercise.Measure == MeasureUnit.Seconds ? "Unit_SecondsName" : "Unit_RepsName"];
        return exercise.PerSide ? localization.Format("Unit_PerSide", unit) : unit;
    }

    public IReadOnlyList<WeekdayText> Weekdays()
    {
        var format = localization.Culture.DateTimeFormat;
        return Enumerable.Range(0, 7)
            .Select(offset => (DayOfWeek)(((int)format.FirstDayOfWeek + offset) % 7))
            .Select(day => new WeekdayText(day, format.GetAbbreviatedDayName(day), format.GetDayName(day)))
            .ToList();
    }

    public string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
}
