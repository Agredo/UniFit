using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;

namespace UniFit.Services.Plans;

public interface IPlanSuggestionService
{
    /// <summary>Builds a plan from the exercise catalog. The same wish always gives the same plan.</summary>
    /// <param name="wish">What the plan should look like.</param>
    /// <param name="inventory">Only used when the wish asks for weights.</param>
    TrainingPlan Suggest(PlanWish wish, Inventory inventory);

    /// <summary>The focuses that fit goals, for somebody who chose nothing else.</summary>
    IReadOnlyList<PlanCategory> FocusesOf(IEnumerable<string> exerciseIds);

    /// <returns>An exercise that mainly trains the muscle and is possible with the equipment, or null.</returns>
    string? ExerciseFor(Muscle muscle, int level, Inventory inventory, IReadOnlySet<string> used);
}
