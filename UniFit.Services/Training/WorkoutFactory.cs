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

    public Workout FromPrescription(Goal goal, Prescription prescription)
    {
        var exercise = exercises.Get(prescription.ExerciseId);
        var steps = new List<WorkoutStep>();
        for (var set = 1; set <= prescription.Sets; set++)
        {
            AddSet(steps, exercise, prescription.Amount, prescription.RestSeconds, set, prescription.Sets, prescription.Kind == DayKind.Test, prescription.Kilograms);
        }

        return new Workout(exercises.NameOf(exercise.Id), WithoutFinalRest(steps), goal.Id, prescription.Kind);
    }

    public Workout FromExercise(string exerciseId)
    {
        var exercise = exercises.Get(exerciseId);
        var steps = new List<WorkoutStep>();
        for (var set = 1; set <= SingleSets; set++)
        {
            AddSet(steps, exercise, exercise.Measure == MeasureUnit.Seconds ? SingleSeconds : SingleReps, SingleRest, set, SingleSets, isTest: false);
        }

        return new Workout(exercises.NameOf(exerciseId), WithoutFinalRest(steps));
    }

    public Workout FromPlan(TrainingPlan plan, PlanWorkout workout, int week)
    {
        var growth = Math.Pow(1 + (plan.WeeklyIncreasePercent / 100d), Math.Clamp(week, 0, Math.Max(0, plan.Weeks - 1)));
        var steps = new List<WorkoutStep>();
        for (var round = 1; round <= workout.Rounds; round++)
        {
            foreach (var item in workout.Items)
            {
                // With weights the progress comes from the last session, not from the calendar.
                var exercise = exercises.Get(item.ExerciseId);
                var amount = exercise.Load == LoadKind.None ? (int)Math.Round(item.Amount * growth, MidpointRounding.AwayFromZero) : item.Amount;
                AddSet(steps, exercise, amount, workout.RestSeconds, round, workout.Rounds, isTest: false);
            }
        }

        return new Workout(localization.Pick(workout.Name) ?? plan.Id, WithoutFinalRest(steps), PlanId: plan.Id);
    }

    private static void AddSet(List<WorkoutStep> steps, Exercise exercise, int amount, int rest, int number, int count, bool isTest, double? kilograms = null)
    {
        if (exercise.PerSide)
        {
            steps.Add(new WorkoutStep(exercise.Id, exercise.Measure, amount, ChangeSideSeconds, number, count, Side: 1, IsOpenEnded: isTest, Kilograms: kilograms));
            steps.Add(new WorkoutStep(exercise.Id, exercise.Measure, amount, rest, number, count, Side: 2, IsOpenEnded: isTest, Kilograms: kilograms));
            return;
        }

        steps.Add(new WorkoutStep(exercise.Id, exercise.Measure, amount, rest, number, count, IsOpenEnded: isTest, Kilograms: kilograms));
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
