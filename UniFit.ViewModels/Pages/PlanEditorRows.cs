using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;

namespace UniFit.ViewModels.Pages;

/// <summary>One exercise in the plan editor. Closed it is one line, open it shows what can be changed.</summary>
public partial class PlanItemRow : ObservableObject
{
    private const int GuessedMaximum = 10;

    private readonly PlanItem item;
    private readonly bool isMeasurable;
    private readonly int today;
    private readonly Action changed;
    private readonly WeightChoice findsWeight;
    private bool hasNewKnowledge;

    /// <param name="item">What is stored in the plan.</param>
    /// <param name="exercise">Its exercise.</param>
    /// <param name="name">Name of the exercise.</param>
    /// <param name="unit">What an amount counts.</param>
    /// <param name="weights">The own weights that fit, or none.</param>
    /// <param name="automatic">Stands for letting the app find the weight to begin with.</param>
    /// <param name="lastKilograms">What was used last time, to begin with.</param>
    /// <param name="today">The day that is noted when the user enters what works.</param>
    /// <param name="changed">Called after every change of a value.</param>
    public PlanItemRow(PlanItem item, Exercise exercise, string name, string unit, IReadOnlyList<WeightChoice> weights, string automatic, double? lastKilograms, int today, Action changed)
    {
        this.item = item;
        this.today = today;
        this.changed = changed;
        isMeasurable = exercise.Category is not (ExerciseCategory.Yoga or ExerciseCategory.Cardio);
        HasWeight = exercise.Load != LoadKind.None;
        Name = name;
        Unit = unit;
        Weights = weights;
        amount = item.Amount;
        knowsMaximum = item.KnownMax is not null;
        knownMaximum = item.KnownMax ?? GuessedMaximum;
        knownWeight = weights.FirstOrDefault(weight => weight.Kilograms == (item.KnownKilograms ?? lastKilograms)) ?? weights.FirstOrDefault();
        findsWeight = new WeightChoice(0, automatic);
        StartWeights = [findsWeight, .. weights];
        startWeight = weights.FirstOrDefault(weight => weight.Kilograms == item.KnownKilograms) ?? findsWeight;
    }

    public string ExerciseId => item.ExerciseId;

    public string Name { get; }

    public string Unit { get; }

    public bool HasWeight { get; }

    public IReadOnlyList<WeightChoice> Weights { get; }

    /// <summary>The own weights, and before them the choice to have a fitting one found.</summary>
    public IReadOnlyList<WeightChoice> StartWeights { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Marker))]
    private bool isExpanded;

    /// <summary>What comes out of it for this user.</summary>
    [ObservableProperty]
    private string summary = string.Empty;

    /// <summary>One of the user's goals decides about the amount.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsAmount), nameof(CanKnow), nameof(ShowsKnown), nameof(ShowsWeight), nameof(ShowsStartWeight))]
    private bool isSteered;

    /// <summary>The plan follows what the user can do. Otherwise the numbers here are final.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsAmount), nameof(CanKnow), nameof(ShowsKnown), nameof(ShowsWeight), nameof(ShowsStartWeight))]
    private bool isAdaptive = true;

    [ObservableProperty]
    private int amount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsKnown), nameof(ShowsWeight), nameof(ShowsStartWeight))]
    private bool knowsMaximum;

    [ObservableProperty]
    private int knownMaximum;

    [ObservableProperty]
    private WeightChoice? knownWeight;

    /// <summary>How to put together the weight of this exercise.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBar))]
    private BarPicture? bar;

    public bool HasBar => Bar is not null;

    /// <summary>The weight to begin with, for somebody who does not know yet how many work with it.</summary>
    [ObservableProperty]
    private WeightChoice? startWeight;

    public string Marker => IsExpanded ? "▲" : "▼";

    /// <summary>Without a weight the amount comes from what the user can do, so there is nothing to enter.</summary>
    public bool ShowsAmount => !IsSteered && (!IsAdaptive || HasWeight || !isMeasurable);

    public bool CanKnow => !IsSteered && IsAdaptive && isMeasurable && (!HasWeight || Weights.Count > 0);

    public bool ShowsKnown => CanKnow && KnowsMaximum;

    public bool ShowsWeight => CanChooseWeight && (!IsAdaptive || KnowsMaximum);

    public bool ShowsStartWeight => CanChooseWeight && !ShowsWeight;

    private bool CanChooseWeight => HasWeight && Weights.Count > 0 && !IsSteered;

    private bool HasStartWeight => StartWeight is not null && StartWeight != findsWeight;

    partial void OnAmountChanged(int value) => changed();

    partial void OnKnowsMaximumChanged(bool value)
    {
        if (value && HasStartWeight)
        {
            KnownWeight = StartWeight;
        }

        OnKnowledgeChanged();
    }

    partial void OnKnownMaximumChanged(int value) => OnKnowledgeChanged();

    partial void OnKnownWeightChanged(WeightChoice? value) => OnKnowledgeChanged();

    partial void OnStartWeightChanged(WeightChoice? value) => OnKnowledgeChanged();

    public PlanItem ToItem() => new()
    {
        ExerciseId = ExerciseId,
        Amount = Amount,
        KnownMax = KnowsMaximum ? KnownMaximum : null,
        KnownKilograms = !HasWeight ? null
            : KnowsMaximum || !IsAdaptive ? KnownWeight?.Kilograms
            : HasStartWeight ? StartWeight!.Kilograms : null,
        KnownDay = hasNewKnowledge ? today : item.KnownDay,
    };

    private void OnKnowledgeChanged()
    {
        hasNewKnowledge = true;
        changed();
    }
}

/// <summary>An exercise that would close a gap in the plan.</summary>
/// <param name="MuscleText">What it adds.</param>
/// <param name="AddText">Says which workout gets it, if there are several.</param>
public sealed record GapRow(string ExerciseId, string Name, string MuscleText, string AddText, IReadOnlyList<Muscle> Muscles);

/// <summary>One workout in the plan editor.</summary>
public partial class PlanWorkoutRow(string name, int rounds, int restSeconds, IEnumerable<PlanItemRow> items, Action changed) : ObservableObject
{
    [ObservableProperty]
    private string name = name;

    [ObservableProperty]
    private int rounds = rounds;

    [ObservableProperty]
    private int restSeconds = restSeconds;

    [ObservableProperty]
    private string summary = string.Empty;

    /// <summary>How long it takes, or empty without exercises.</summary>
    [ObservableProperty]
    private string timeText = string.Empty;

    [ObservableProperty]
    private bool isExpanded;

    public ObservableCollection<PlanItemRow> Items { get; } = new(items);

    partial void OnNameChanged(string value) => changed();

    partial void OnRoundsChanged(int value) => changed();

    partial void OnRestSecondsChanged(int value) => changed();

    public PlanWorkout ToWorkout() => new()
    {
        Name = { [LocalizationService.AnyLanguage] = Name },
        Rounds = Rounds,
        RestSeconds = RestSeconds,
        Items = Items.Select(item => item.ToItem()).ToList(),
    };
}
