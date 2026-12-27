using AgredoApplication.SportScience.Strength;
using UniFit.Models.Exercises;

namespace UniFit.Services.Equipment;

/// <summary>
/// Makes sets with different weights comparable. For carrying and holding there is no formula, so
/// four seconds count as one repetition. That is a rule of our own, not from a study.
/// </summary>
public static class LoadStrength
{
    private const double SecondsPerRepetition = 4;
    private const double LargestAmount = 999;

    /// <summary>Keeps 9.9999999 from becoming 9.</summary>
    private const double Rounding = 1e-6;

    public static double Of(double kilograms, int amount, MeasureUnit unit) => RepetitionMaximum.Of(kilograms, amount / DivisorOf(unit));

    /// <summary>Repetitions or seconds that are possible with a weight.</summary>
    public static int AmountWith(double strength, double kilograms, MeasureUnit unit) =>
        (int)Math.Min(LargestAmount, (RepetitionMaximum.RepetitionsWith(strength, kilograms) * DivisorOf(unit)) + Rounding);

    /// <summary>The weight that fits an amount.</summary>
    public static double WeightFor(double strength, int amount, MeasureUnit unit) => RepetitionMaximum.WeightFor(strength, amount / DivisorOf(unit));

    private static double DivisorOf(MeasureUnit unit) => unit == MeasureUnit.Seconds ? SecondsPerRepetition : 1;
}
