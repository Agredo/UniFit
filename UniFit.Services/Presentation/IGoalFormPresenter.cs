using UniFit.Models.Goals;
using UniFit.Services.Equipment;

namespace UniFit.Services.Presentation;

/// <summary>What is known about the user while a goal is entered.</summary>
/// <param name="Inventory">The weights at home.</param>
/// <param name="Sessions">The last session of each exercise with a weight.</param>
/// <param name="Bests">The best set of the last weeks for exercises without one.</param>
public sealed record GoalFormSource(Inventory Inventory, IReadOnlyDictionary<string, LastLoad> Sessions, IReadOnlyDictionary<string, int> Bests)
{
    public static GoalFormSource Empty { get; } = new(Inventory.Empty, new Dictionary<string, LastLoad>(), new Dictionary<string, int>());
}

/// <summary>Fields and starting values that fit one exercise.</summary>
/// <param name="IsKnown">False when nothing says what the user can do. Then the first workout measures it.</param>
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
    WeightChoice? CurrentWeight,
    bool IsKnown);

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
