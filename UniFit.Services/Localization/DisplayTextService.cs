using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;

namespace UniFit.Services.Localization;

public sealed class DisplayTextService(ILocalizationService localization) : IDisplayTextService
{
    public string Amount(int amount, MeasureUnit unit) =>
        localization.Format(unit == MeasureUnit.Seconds ? "Unit_Seconds" : amount == 1 ? "Unit_Rep" : "Unit_Reps", amount);

    public string Amount(int amount, Exercise exercise) =>
        exercise.PerSide ? localization.Format("Unit_PerSide", Amount(amount, exercise.Measure)) : Amount(amount, exercise.Measure);

    public string Kilograms(double kilograms) => $"{kilograms.ToString("0.##", localization.Culture)} kg";

    public string Weight(double kilograms, LoadKind load) =>
        load == LoadKind.Pair ? $"2 × {Kilograms(kilograms)}" : Kilograms(kilograms);

    public string AmountWithWeight(int amount, MeasureUnit unit, double? kilograms, LoadKind load) =>
        kilograms is { } weight ? localization.Format("Amount_WithWeight", Amount(amount, unit), Weight(weight, load)) : Amount(amount, unit);

    public string Plates(LoadOption option) =>
        option.Plates.Count == 0
            ? string.Empty
            : localization.Format("Workout_Plates", string.Join(" + ", option.Plates.Select(plate => $"{plate.PerSide} × {Kilograms(plate.Kilograms)}")));

    public string Load(LoadKind load) => localization[$"Load_{load}"];

    public string Needs(IEnumerable<Exercise> exercises)
    {
        var all = exercises.ToList();
        return string.Join(", ", all.Where(e => e.Load != LoadKind.None).Select(e => e.Load).Distinct().Order().Select(Load)
            .Concat(all.SelectMany(e => e.Needs).Distinct().Order().Select(type => localization[$"Equipment_{type}"])));
    }

    public string Muscles(IEnumerable<Muscle> muscles) =>
        string.Join(", ", muscles.Select(muscle => localization[$"Muscle_{muscle}"]));

    public string Category(ExerciseCategory category) => localization[$"Category_{category}"];

    public string Category(PlanCategory category) => localization[$"Category_{category}"];

    public string Level(int level) => localization[$"Level_{Math.Clamp(level, 1, 3)}"];

    public string DayTitle(DayKind kind) => localization[$"Day_{kind}"];

    public string DayHint(DayKind kind) => localization[$"DayHint_{kind}"];

    public string Prescription(Prescription prescription, Exercise exercise)
    {
        var amount = Amount(prescription.Amount, exercise);
        var text = prescription.Kind switch
        {
            DayKind.Test => localization["Prescription_Test"],
            DayKind.Spread => localization.Format("Prescription_Spread", amount, prescription.DayTotal),
            _ when prescription.Sets == 1 => localization.Format("Prescription_OneSet", amount),
            _ => localization.Format("Prescription_Sets", prescription.Sets, amount),
        };
        return prescription.Kilograms is { } kilograms ? $"{text} · {Weight(kilograms, exercise.Load)}" : text;
    }

    public string Forecast(GoalForecast forecast)
    {
        if (forecast.IsReached)
        {
            return localization["Forecast_Reached"];
        }

        return forecast.MinWeeks == forecast.MaxWeeks
            ? localization.Format("Forecast_Weeks", forecast.MaxWeeks)
            : localization.Format("Forecast_Range", forecast.MinWeeks, forecast.MaxWeeks);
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
