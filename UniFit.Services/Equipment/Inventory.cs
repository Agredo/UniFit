using AgredoApplication.SportScience.Equipment;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;

namespace UniFit.Services.Equipment;

/// <summary>What can be done with the things at home.</summary>
public sealed class Inventory(IReadOnlyList<EquipmentItem> items)
{
    private const int BothHands = 2;

    private readonly Dictionary<LoadKind, IReadOnlyList<LoadOption>> options = [];

    public static Inventory Empty { get; } = new([]);

    public bool Has(EquipmentType type) => items.Any(item => item.Type == type && item.Count > 0);

    /// <summary>Every weight that can be put together, from light to heavy.</summary>
    public IReadOnlyList<LoadOption> OptionsFor(LoadKind kind)
    {
        if (!options.TryGetValue(kind, out var result))
        {
            options[kind] = result = Merge(Collect(kind));
        }

        return result;
    }

    public bool CanDo(Exercise exercise) =>
        (exercise.Load == LoadKind.None || OptionsFor(exercise.Load).Count > 0) && exercise.Needs.All(Has);

    private IEnumerable<LoadOption> Collect(LoadKind kind) => kind switch
    {
        LoadKind.Single => [.. Fixed(EquipmentType.Dumbbell, 1), .. Fixed(EquipmentType.Kettlebell, 1), .. Loaded(EquipmentType.DumbbellHandle, 1)],
        LoadKind.Pair => [.. Fixed(EquipmentType.Dumbbell, BothHands), .. Fixed(EquipmentType.Kettlebell, BothHands), .. Loaded(EquipmentType.DumbbellHandle, BothHands)],
        LoadKind.Barbell => Loaded(EquipmentType.Barbell, 1),
        LoadKind.CurlBar => Loaded(EquipmentType.CurlBar, 1),
        LoadKind.Kettlebell => Fixed(EquipmentType.Kettlebell, 1),
        _ => [],
    };

    private IEnumerable<LoadOption> Fixed(EquipmentType type, int needed) =>
        WeightsOf(type, needed).Select(kilograms => new LoadOption(kilograms, []));

    private IEnumerable<LoadOption> Loaded(EquipmentType type, int needed)
    {
        var plates = items.Where(item => item.Type == EquipmentType.Plate).Select(item => new PlateStock(item.Kilograms, item.Count)).ToList();
        return WeightsOf(type, needed).SelectMany(empty => PlateCalculator.Combine(empty, plates, needed));
    }

    // Two entries with one piece each are a pair as well.
    private IEnumerable<double> WeightsOf(EquipmentType type, int needed) =>
        items.Where(item => item.Type == type)
            .GroupBy(item => item.Kilograms)
            .Where(group => group.Sum(item => item.Count) >= needed)
            .Select(group => group.Key);

    private static List<LoadOption> Merge(IEnumerable<LoadOption> all) =>
        all.GroupBy(option => option.Kilograms)
            .Select(group => group.MinBy(option => option.Plates.Sum(plate => plate.PerSide))!)
            .OrderBy(option => option.Kilograms)
            .ToList();
}
