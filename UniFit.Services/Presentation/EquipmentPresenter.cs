using System.Globalization;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Services.Equipment;
using UniFit.Services.Localization;

namespace UniFit.Services.Presentation;

public sealed record EquipmentCard(Guid Id, string Name, string Details);

/// <summary>The weights that can be put together for one way of holding them.</summary>
public sealed record LoadSummary(string Name, string Weights);

public sealed record EquipmentOverview(
    IReadOnlyList<EquipmentCard> Items,
    IReadOnlyList<LoadSummary> Loads,
    bool HasBench,
    bool HasRack,
    bool HasPullUpBar);

public interface IEquipmentPresenter
{
    /// <summary>Everything that has a weight.</summary>
    IReadOnlyList<FilterOption> TypeOptions();

    Task<EquipmentOverview> GetAsync();

    /// <returns>What has to be corrected, or null when it was added.</returns>
    Task<string?> AddAsync(string? typeKey, string weight, int count);
}

public sealed class EquipmentPresenter(
    IEquipmentService equipment,
    IDisplayTextService texts,
    ILocalizationService localization) : IEquipmentPresenter
{
    private const double Lightest = .25;
    private const double Heaviest = 100;

    /// <summary>More weights than this are shown as a range.</summary>
    private const int LongestList = 12;

    private static readonly EquipmentType[] Weighted =
        [EquipmentType.Dumbbell, EquipmentType.DumbbellHandle, EquipmentType.Barbell, EquipmentType.CurlBar, EquipmentType.Plate, EquipmentType.Kettlebell];

    private static readonly LoadKind[] Kinds = [LoadKind.Single, LoadKind.Pair, LoadKind.Barbell, LoadKind.CurlBar];

    public IReadOnlyList<FilterOption> TypeOptions() =>
        Weighted.Select(type => new FilterOption(type.ToString(), localization[$"Equipment_{type}"])).ToList();

    public async Task<EquipmentOverview> GetAsync()
    {
        var items = await equipment.GetItemsAsync();
        var inventory = await equipment.GetInventoryAsync();
        return new EquipmentOverview(
            items.Where(item => Weighted.Contains(item.Type))
                .Select(item => new EquipmentCard(item.Id, localization[$"Equipment_{item.Type}"], localization.Format("Equipment_Pieces", item.Count, texts.Kilograms(item.Kilograms))))
                .ToList(),
            Kinds.Where(kind => inventory.OptionsFor(kind).Count > 0).Select(kind => new LoadSummary(texts.Load(kind), WeightsText(inventory, kind))).ToList(),
            inventory.Has(EquipmentType.Bench),
            inventory.Has(EquipmentType.Rack),
            inventory.Has(EquipmentType.PullUpBar));
    }

    public async Task<string?> AddAsync(string? typeKey, string weight, int count)
    {
        if (!Enum.TryParse<EquipmentType>(typeKey, out var type))
        {
            return localization["Equipment_ChooseType"];
        }

        if (!NumberInput.TryParse(weight, Lightest, Heaviest, out var kilograms))
        {
            return localization.Format(
                "Profile_OutOfRange",
                localization["Equipment_Weight"],
                Lightest.ToString(localization.Culture),
                Heaviest.ToString(CultureInfo.InvariantCulture));
        }

        await equipment.AddAsync(type, kilograms, count);
        return null;
    }

    private string WeightsText(Inventory inventory, LoadKind kind)
    {
        var weights = inventory.OptionsFor(kind).Select(option => option.Kilograms).ToList();
        return weights.Count > LongestList
            ? localization.Format("Equipment_Range", weights.Count, texts.Kilograms(weights[0]), texts.Kilograms(weights[^1]))
            : string.Join(" · ", weights.Select(texts.Kilograms));
    }
}
