namespace AgredoApplication.SportScience.Equipment;

/// <param name="Kilograms">Weight of one plate.</param>
/// <param name="Count">How many there are in total.</param>
public readonly record struct PlateStock(double Kilograms, int Count);

/// <param name="Kilograms">Weight of one plate.</param>
/// <param name="PerSide">How many go on each end.</param>
public readonly record struct PlateUse(double Kilograms, int PerSide);

/// <param name="Kilograms">Weight of one implement with its plates.</param>
/// <param name="Plates">What to put on each end, heaviest first. Empty for fixed weights and empty bars.</param>
/// <param name="IsEmptyBar">Tells a bar without plates from a fixed weight.</param>
public sealed record LoadOption(double Kilograms, IReadOnlyList<PlateUse> Plates, bool IsEmptyBar = false);

/// <summary>Finds every weight that can really be loaded. Both ends always carry the same plates.</summary>
public static class PlateCalculator
{
    private const int GramsPerKilogram = 1000;

    /// <param name="emptyKilograms">Weight of the bar or handle.</param>
    /// <param name="plates">All plates that fit.</param>
    /// <param name="implements">How many bars are loaded alike, 2 for a pair of dumbbells.</param>
    /// <returns>Sorted from light to heavy. Of several ways to one weight, the one with the fewest plates.</returns>
    public static IReadOnlyList<LoadOption> Combine(double emptyKilograms, IEnumerable<PlateStock> plates, int implements = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(implements, 1);

        // Whole grams, because sums of 1.25 and 0.5 must meet exactly.
        var bySide = new Dictionary<long, IReadOnlyList<PlateUse>> { [0] = [] };
        var stock = plates
            .GroupBy(plate => ToGrams(plate.Kilograms))
            .Select(group => (Grams: group.Key, PerSide: group.Sum(plate => plate.Count) / (2 * implements)))
            .Where(plate => plate is { Grams: > 0, PerSide: > 0 })
            .OrderByDescending(plate => plate.Grams);

        foreach (var (grams, perSide) in stock)
        {
            foreach (var (side, used) in bySide.ToList())
            {
                for (var count = 1; count <= perSide; count++)
                {
                    IReadOnlyList<PlateUse> next = [.. used, new PlateUse(grams / (double)GramsPerKilogram, count)];
                    var weight = side + (count * grams);
                    if (!bySide.TryGetValue(weight, out var known) || PlatesIn(next) < PlatesIn(known))
                    {
                        bySide[weight] = next;
                    }
                }
            }
        }

        var empty = ToGrams(emptyKilograms);
        return bySide
            .OrderBy(entry => entry.Key)
            .Select(entry => new LoadOption((empty + (2 * entry.Key)) / (double)GramsPerKilogram, entry.Value, IsEmptyBar: entry.Key == 0))
            .ToList();
    }

    private static int PlatesIn(IReadOnlyList<PlateUse> plates) => plates.Sum(plate => plate.PerSide);

    private static long ToGrams(double kilograms) => (long)Math.Round(kilograms * GramsPerKilogram);
}
