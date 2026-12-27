using UniFit.Models.Exercises;

namespace UniFit.Services.Equipment;

/// <summary>Weights that can usually be bought. They allow a goal beyond the own equipment.</summary>
public static class CommonWeights
{
    private const double PlateStep = 2.5;

    private static readonly IReadOnlyList<double> Dumbbells =
        Range(1, 10, 1).Concat(Range(10, 50, 2)).Concat(Range(10, 50, PlateStep)).Distinct().Order().ToList();

    private static readonly IReadOnlyList<double> Barbells = Range(10, 200, PlateStep).ToList();
    private static readonly IReadOnlyList<double> CurlBars = Range(5, 80, PlateStep).ToList();
    private static readonly IReadOnlyList<double> Kettlebells = Range(4, 48, 4).ToList();

    public static IReadOnlyList<double> For(LoadKind kind) => kind switch
    {
        LoadKind.Barbell => Barbells,
        LoadKind.CurlBar => CurlBars,
        LoadKind.Kettlebell => Kettlebells,
        LoadKind.None => [],
        _ => Dumbbells,
    };

    public static double Above(double kilograms, LoadKind kind) =>
        For(kind).FirstOrDefault(weight => weight > kilograms, kilograms + PlateStep);

    private static IEnumerable<double> Range(double from, double to, double step)
    {
        for (var weight = from; weight <= to; weight += step)
        {
            yield return weight;
        }
    }
}
