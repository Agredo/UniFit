using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;

namespace UniFit.Services.Plans;

public interface IPlanSuggestionService
{
    /// <summary>Builds a plan from the exercise catalog. The same wish always gives the same plan.</summary>
    /// <param name="wish">What the plan should look like.</param>
    /// <param name="inventory">Only used when the wish asks for weights.</param>
    /// <param name="records">Earlier workouts, newest first. They show how much fits into the time.</param>
    TrainingPlan Suggest(PlanWish wish, Inventory inventory, IReadOnlyList<WorkoutRecord>? records = null);

    /// <summary>The focuses that fit goals, for somebody who chose nothing else.</summary>
    IReadOnlyList<PlanCategory> FocusesOf(IEnumerable<string> exerciseIds);

    /// <returns>The exercise that does most for the muscles and is possible with the equipment, or null.</returns>
    string? ExerciseFor(IReadOnlyCollection<Muscle> muscles, int level, Inventory inventory, IReadOnlySet<string> used);
}
