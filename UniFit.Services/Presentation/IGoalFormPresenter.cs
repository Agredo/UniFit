using UniFit.Models.Goals;
using UniFit.Services.Equipment;

namespace UniFit.Services.Presentation;

/// <summary>What is known about the user while a goal is entered.</summary>
public sealed record GoalFormSource(Inventory Inventory, IReadOnlyDictionary<string, LastLoad> Sessions)
{
    public static GoalFormSource Empty { get; } = new(Inventory.Empty, new Dictionary<string, LastLoad>());
}

/// <summary>Fields and starting values that fit one exercise.</summary>
public sealed record GoalForm(
    bool HasWeight,
    int Target,
    int CurrentMax,
    int Step,
    int Minimum,
    int Maximum,
    IReadOnlyList<WeightChoice> TargetWeights,
    IReadOnlyList<WeightChoice> CurrentWeights,
    WeightChoice? TargetWeight,
    WeightChoice? CurrentWeight);

/// <param name="IsComplete">True when the goal can be saved.</param>
public sealed record GoalPreview(string TargetText, string CurrentText, string ForecastText, string WarningText, bool IsComplete)
{
    public bool HasWarning => WarningText.Length > 0;
}

public interface IGoalFormPresenter
{
    Task<GoalFormSource> LoadAsync();
    GoalForm Describe(string exerciseId, GoalFormSource source);
    GoalPreview Preview(GoalDraft draft, GoalFormSource source);
}
