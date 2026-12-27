using UniFit.Data.Content;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;

namespace UniFit.Services.Guidance;

public interface IStarterPlans
{
    /// <summary>Built-in plans that fit, best first. Never one that needs something else than <paramref name="equipment"/>.</summary>
    IReadOnlyList<TrainingPlan> Suggest(IReadOnlyCollection<PlanCategory> categories, int level, int daysPerWeek, IReadOnlySet<EquipmentType> equipment);
}

public sealed class StarterPlans(IContentCatalog content) : IStarterPlans
{
    private const int MaximumSuggestions = 3;

    public IReadOnlyList<TrainingPlan> Suggest(IReadOnlyCollection<PlanCategory> categories, int level, int daysPerWeek, IReadOnlySet<EquipmentType> equipment)
    {
        var exercises = content.Exercises.ToDictionary(exercise => exercise.Id);
        return content.Plans
            .Where(plan => categories.Contains(plan.Category) && plan.Level <= level + 1)
            .Select(plan => (Plan: plan, Exercises: plan.Workouts.SelectMany(workout => workout.Items).Select(item => exercises[item.ExerciseId]).ToList()))
            .Where(candidate => candidate.Exercises.All(exercise => CanDo(exercise, equipment)))
            // Whoever owns weights wants to use them.
            .OrderByDescending(candidate => candidate.Exercises.Any(exercise => exercise.Load != LoadKind.None))
            .ThenBy(candidate => Math.Abs(candidate.Plan.Level - level))
            .ThenBy(candidate => Math.Abs(candidate.Plan.DaysPerWeek - daysPerWeek))
            .Take(MaximumSuggestions)
            .Select(candidate => candidate.Plan)
            .ToList();
    }

    private static bool CanDo(Exercise exercise, IReadOnlySet<EquipmentType> equipment) =>
        exercise.Needs.All(equipment.Contains) && exercise.Load switch
        {
            LoadKind.None => true,
            LoadKind.Single => equipment.Contains(EquipmentType.Dumbbell) || equipment.Contains(EquipmentType.Kettlebell),
            LoadKind.Pair => equipment.Contains(EquipmentType.Dumbbell),
            LoadKind.Kettlebell => equipment.Contains(EquipmentType.Kettlebell),
            LoadKind.Barbell => equipment.Contains(EquipmentType.Barbell),
            LoadKind.CurlBar => equipment.Contains(EquipmentType.CurlBar),
            _ => false,
        };
}
