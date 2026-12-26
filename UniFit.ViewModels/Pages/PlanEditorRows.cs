using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Models.Plans;
using UniFit.Services.Localization;

namespace UniFit.ViewModels.Pages;

/// <summary>One exercise in the plan editor.</summary>
public partial class PlanItemRow(string exerciseId, string name, string unit, int amount) : ObservableObject
{
    public string ExerciseId { get; } = exerciseId;

    public string Name { get; } = name;

    public string Unit { get; } = unit;

    [ObservableProperty]
    private int amount = amount;

    public PlanItem ToItem() => new() { ExerciseId = ExerciseId, Amount = Amount };
}

/// <summary>One workout in the plan editor.</summary>
public partial class PlanWorkoutRow(string name, int rounds, int restSeconds, IEnumerable<PlanItemRow> items) : ObservableObject
{
    [ObservableProperty]
    private string name = name;

    [ObservableProperty]
    private int rounds = rounds;

    [ObservableProperty]
    private int restSeconds = restSeconds;

    public ObservableCollection<PlanItemRow> Items { get; } = new(items);

    public PlanWorkout ToWorkout() => new()
    {
        Name = { [LocalizationService.AnyLanguage] = Name },
        Rounds = Rounds,
        RestSeconds = RestSeconds,
        Items = Items.Select(item => item.ToItem()).ToList(),
    };
}
