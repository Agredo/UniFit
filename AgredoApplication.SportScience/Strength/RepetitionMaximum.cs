namespace AgredoApplication.SportScience.Strength;

/// <summary>
/// Compares sets with different weights through the estimated one-repetition maximum, using the
/// widespread formula of Epley: weight × (1 + repetitions / 30). Estimates of this kind are most
/// accurate below ten repetitions, see https://pubmed.ncbi.nlm.nih.gov/18714230/.
/// </summary>
public static class RepetitionMaximum
{
    private const double RepetitionsPerWeight = 30;

    /// <summary>Weight that could be moved once, judged by a set with a lighter one.</summary>
    public static double Of(double kilograms, double repetitions)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(kilograms);
        ArgumentOutOfRangeException.ThrowIfNegative(repetitions);
        return kilograms * (1 + (repetitions / RepetitionsPerWeight));
    }

    /// <summary>Weight that fits a number of repetitions.</summary>
    public static double WeightFor(double maximum, double repetitions) => maximum / (1 + (repetitions / RepetitionsPerWeight));

    /// <summary>Repetitions that are possible with a weight. 0 when it is too heavy.</summary>
    public static double RepetitionsWith(double maximum, double kilograms)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kilograms);
        return Math.Max(0, ((maximum / kilograms) - 1) * RepetitionsPerWeight);
    }
}
