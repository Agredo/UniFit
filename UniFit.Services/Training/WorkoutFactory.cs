using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;

namespace UniFit.Services.Training;

public sealed class WorkoutFactory(IExerciseService exercises, ILocalizationService localization) : IWorkoutFactory
{
    private const int ChangeSideSeconds = 8;
    private const int SingleSets = 3;
    private const int SingleReps = 8;
    private const int SingleSeconds = 30;
    private const int SingleRest = 90;

    public Workout FromExercise(string exerciseId)
    {
        var exercise = exercises.Get(exerciseId);
        var steps = new List<WorkoutStep>();
        for (var set = 1; set <= SingleSets; set++)
        {
            AddSet(steps, exercise, exercise.Measure == MeasureUnit.Seconds ? SingleSeconds : SingleReps, SingleRest, set, SingleSets, isOpen: false);
        }

        return new Workout(exercises.NameOf(exerciseId), WithoutFinalRest(steps));
    }

    public Workout FromPlan(TrainingPlan plan, PlanWorkout workout) => FromTargets(plan, workout, workout.Items.Select(item =>
    {
        var exercise = exercises.Get(item.ExerciseId);
        return new ExerciseTarget(exercise.Id, exercise.Measure, exercise.PerSide, workout.Rounds, item.Amount, null, TargetSource.Fixed);
    }).ToList());

    public Workout FromTargets(TrainingPlan plan, PlanWorkout workout, IReadOnlyList<ExerciseTarget> targets)
    {
        var steps = new List<WorkoutStep>();
        for (var round = 1; round <= targets.Max(target => target.Sets); round++)
        {
            foreach (var target in targets.Where(target => round <= target.Sets))
            {
                // Without a weight one open set shows what is possible. With a weight the user says how it felt.
                var isFirst = round == 1;
                var isOpen = isFirst && (target.IsTest || (target.IsMeasured && target.Kilograms is null));
                AddSet(
                    steps,
                    exercises.Get(target.ExerciseId),
                    target.Amount,
                    workout.RestSeconds,
                    round,
                    target.Sets,
                    isOpen,
                    target.Kilograms,
                    isFirst && target.IsMeasured,
                    target.Goal?.Id,
                    target.Kind,
                    target.PlannedAmount);
            }
        }

        return new Workout(localization.Pick(workout.Name) ?? plan.Id, WithoutFinalRest(steps), PlanId: plan.Id);
    }

    private static void AddSet(
        List<WorkoutStep> steps,
        Exercise exercise,
        int amount,
        int rest,
        int number,
        int count,
        bool isOpen,
        double? kilograms = null,
        bool isMeasuring = false,
        Guid? goalId = null,
        DayKind? kind = null,
        int? planned = null)
    {
        var step = new WorkoutStep(exercise.Id, exercise.Measure, amount, rest, number, count, 0, isOpen, kilograms, isMeasuring, goalId, kind, planned);
        if (!exercise.PerSide)
        {
            steps.Add(step);
            return;
        }

        // How a weight felt is asked once, after both sides.
        steps.Add(step with { RestAfterSeconds = ChangeSideSeconds, Side = 1, IsMeasuring = isMeasuring && kilograms is null });
        steps.Add(step with { Side = 2 });
    }

    private static IReadOnlyList<WorkoutStep> WithoutFinalRest(List<WorkoutStep> steps)
    {
        if (steps.Count > 0)
        {
            steps[^1] = steps[^1] with { RestAfterSeconds = 0 };
        }

        return steps;
    }
}
