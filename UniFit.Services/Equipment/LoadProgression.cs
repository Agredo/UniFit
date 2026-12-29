using UniFit.Models.Exercises;
using UniFit.Models.Goals;

namespace UniFit.Services.Equipment;

/// <param name="Kilograms">Weight that was used.</param>
/// <param name="Done">Repetitions or seconds per set.</param>
public sealed record LoadedSession(double Kilograms, IReadOnlyList<int> Done, Effort? Effort);

public sealed record NextLoad(double Kilograms, int Amount);

/// <summary>
/// Double progression: first more repetitions with the same weight, then the next weight that is
/// there. At home the steps are often large, so a big one has to be earned with extra repetitions.
/// </summary>
public static class LoadProgression
{
    private const int RepRange = 4;
    private const int SecondRange = 15;
    private const int SecondStep = 5;
    private const double LargeStep = .2;
    private const int MaximumReps = 30;
    private const int MaximumSeconds = 120;

    /// <summary>The first session of somebody who knows what works: a weight that surely fits, never above the known one.</summary>
    /// <param name="kilograms">The known weight.</param>
    /// <param name="maximum">Repetitions or seconds that work with it.</param>
    /// <param name="amount">What a set should have.</param>
    /// <param name="reserve">What should be left over after a set.</param>
    /// <param name="unit">Repetitions or seconds.</param>
    /// <param name="weights">Weights that are there, from light to heavy. At least one.</param>
    public static NextLoad Start(double kilograms, int maximum, int amount, int reserve, MeasureUnit unit, IReadOnlyList<double> weights)
    {
        var strength = LoadStrength.Of(kilograms, maximum, unit);
        var fitting = weights.Where(weight => weight <= kilograms && LoadStrength.AmountWith(strength, weight, unit) >= amount + reserve).ToList();
        return fitting.Count > 0
            ? new NextLoad(fitting[^1], amount)
            : new NextLoad(weights[0], Math.Clamp(LoadStrength.AmountWith(strength, weights[0], unit) - reserve, 1, amount));
    }

    /// <param name="last">The latest session of the exercise, or null for the first time.</param>
    /// <param name="from">Lower end of the range, the amount of the plan.</param>
    /// <param name="unit">Repetitions or seconds.</param>
    /// <param name="weights">Weights that are there, from light to heavy. At least one.</param>
    public static NextLoad Next(LoadedSession? last, int from, MeasureUnit unit, IReadOnlyList<double> weights)
    {
        if (last is null || last.Done.Count == 0)
        {
            return new NextLoad(weights[0], from);
        }

        var (range, step, maximum) = unit == MeasureUnit.Seconds ? (SecondRange, SecondStep, MaximumSeconds) : (RepRange, 1, MaximumReps);
        var to = from + range;
        var worst = last.Done.Min();
        var isHard = last.Effort == Effort.Hard;

        // The weight may be gone since then. The next lighter one is the safe choice.
        var current = weights.LastOrDefault(weight => weight <= last.Kilograms, weights[0]);

        if (worst < from)
        {
            return isHard && weights.Any(weight => weight < current)
                ? new NextLoad(weights.Last(weight => weight < current), from)
                : new NextLoad(current, from);
        }

        if (worst >= to && !isHard)
        {
            var heavier = weights.FirstOrDefault(weight => weight > current);
            var isLarge = current > 0 && (heavier - current) / current > LargeStep;
            if (heavier > 0 && (!isLarge || worst >= Math.Max(to, Math.Min(to + range, maximum))))
            {
                return new NextLoad(heavier, from);
            }

            return new NextLoad(current, Math.Min(worst + step, Math.Max(maximum, to)));
        }

        return new NextLoad(current, isHard ? Math.Min(worst, to) : Math.Min(worst + step, to));
    }
}
