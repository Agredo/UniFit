using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Training;

namespace UniFit.Services.Presentation;

/// <summary>The exercises of a workout with what the user started with, does now and wants to reach.</summary>
internal sealed class PlanRows(IWorkoutPlanner planner, IExerciseService exercises, IDisplayTextService texts, ILocalizationService localization)
{
    /// <param name="plan">The plan of the workout.</param>
    /// <param name="workout">One of its workouts.</param>
    /// <param name="state">What is known about the user.</param>
    /// <param name="running">Only when the user follows the plan. Then the rows also say how it began.</param>
    public IReadOnlyList<PlanExerciseRow> Of(TrainingPlan plan, PlanWorkout workout, TrainingState state, ActivePlan? running)
    {
        var done = running is null
            ? []
            : state.Records.Where(record => record.Day >= running.StartedDay).Reverse().ToList();
        return planner.TargetsOf(plan, workout, state).Select(target =>
        {
            var exercise = exercises.Get(target.ExerciseId);
            return new PlanExerciseRow(
                exercise.Id,
                exercises.NameOf(exercise.Id),
                texts.Target(target),
                FirstOf(done, exercise),
                target.Goal is { } goal ? GoalText(goal) : string.Empty);
        }).ToList();
    }

    private string FirstOf(IEnumerable<WorkoutRecord> oldestFirst, Exercise exercise)
    {
        foreach (var record in oldestFirst)
        {
            // A measuring set goes further than the plan. It counts as much as the sets that followed from it.
            var sets = record.Sets.Where(set => set.ExerciseId == exercise.Id).ToList();
            var working = PerformedSets.Of(sets.Where(set => set.Prescribed > 0), exercise);
            var most = working.Select(set => set.Amount).DefaultIfEmpty(int.MaxValue).Max();
            var first = PerformedSets.Of(sets.Where(set => set.Prescribed == 0), exercise)
                .Select(set => set with { Amount = Math.Min(set.Amount, most) })
                .Concat(working)
                .Where(set => set.Amount > 0)
                .ToList();
            if (first.Count > 0)
            {
                // The weight can change in the first workout. The last one is where the user really started.
                var kilograms = first[^1].Kilograms;
                return texts.Performed(first.Where(set => set.Kilograms == kilograms).Select(set => set.Amount).ToList(), kilograms, exercise);
            }
        }

        return string.Empty;
    }

    private string GoalText(Goal goal)
    {
        var exercise = exercises.Get(goal.ExerciseId);
        var target = AmountOf(goal.Target, goal.TargetKilograms, exercise);
        return goal.BestSet > 0
            ? localization.Format("Plan_GoalWithBest", target, AmountOf(goal.BestSet, goal.TargetKilograms is null ? null : goal.BestKilograms, exercise))
            : localization.Format("Plan_Goal", target);
    }

    private string AmountOf(int amount, double? kilograms, Exercise exercise)
    {
        var text = texts.Amount(amount, exercise);
        return kilograms is { } weight ? localization.Format("Amount_WithWeight", text, texts.Weight(weight, exercise.Load)) : text;
    }
}
