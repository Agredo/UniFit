using UniFit.Data.Repository;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Time;

namespace UniFit.Services.Training;

public sealed class WorkoutPlanner(
    IRepository repository,
    IWorkoutLogService log,
    IEquipmentService equipment,
    IExerciseService exercises,
    IProgressionService progression,
    IWeightProgressionService weightProgression,
    IWorkoutFactory workouts,
    TimeProvider time) : IWorkoutPlanner
{
    /// <summary>After a longer break the old numbers are no longer true.</summary>
    private const int DaysUntilForgotten = 42;
    private const double ShareAfterBreak = .7;
    private const int LightSets = 2;
    private const int ReserveOfKnown = 2;
    private const int SecondStep = 5;

    // A measuring set is planned with a modest number, whatever the plan says.
    private const int MostRepsToGuess = 12;
    private const int MostSecondsToGuess = 30;

    public async Task<TrainingState> LoadAsync() => new(
        (await repository.GetAllAsync<Goal>()).OrderBy(goal => goal.CreatedDay).ToList(),
        await log.GetAllAsync(),
        await equipment.GetInventoryAsync(),
        time.Today());

    public Workout Build(TrainingPlan plan, PlanWorkout workout, TrainingState state) =>
        workouts.FromTargets(plan, workout, TargetsOf(plan, workout, state));

    public IReadOnlyList<ExerciseTarget> TargetsOf(TrainingPlan plan, PlanWorkout workout, TrainingState state)
    {
        // A goal steers one exercise per workout, also when an easier variation is in there as well.
        var open = plan.IsAdaptive() ? state.Goals.ToList() : [];
        var steered = new Dictionary<PlanItem, Goal>();
        foreach (var matches in new Func<Goal, PlanItem, bool>[] { (goal, item) => goal.ExerciseId == item.ExerciseId, (goal, item) => goal.TrainingExerciseId == item.ExerciseId })
        {
            foreach (var item in workout.Items.Where(item => !steered.ContainsKey(item)))
            {
                if (open.Find(goal => matches(goal, item)) is { } found)
                {
                    steered[item] = found;
                    open.Remove(found);
                }
            }
        }

        return workout.Items.Select(item => TargetOf(plan, workout, item, steered.GetValueOrDefault(item), state)).ToList();
    }

    private ExerciseTarget TargetOf(TrainingPlan plan, PlanWorkout workout, PlanItem item, Goal? goal, TrainingState state)
    {
        var exercise = exercises.Get(item.ExerciseId);
        var basis = new ExerciseTarget(exercise.Id, exercise.Measure, exercise.PerSide, Math.Max(1, workout.Rounds), Math.Max(1, item.Amount), null, TargetSource.Fixed, Load: exercise.Load);
        return goal switch
        {
            { TargetKilograms: not null } => ForWeightGoal(basis, goal, state),
            not null => ForGoal(basis, goal, state),
            _ => exercise.Load != LoadKind.None ? WithWeight(basis, exercise, plan, item, state) : WithoutWeight(basis, exercise, plan, item, state),
        };
    }

    private ExerciseTarget ForGoal(ExerciseTarget basis, Goal goal, TrainingState state)
    {
        if (goal.IsUnmeasured())
        {
            return basis with { ExerciseId = goal.ExerciseId, Amount = GuessOf(basis), PlannedAmount = basis.Amount, Source = TargetSource.Measured, Goal = goal, Kind = DayKind.Test };
        }

        // Null means that nothing is left for today. Whoever trains again anyway gets something easy.
        var work = progression.Prescribe(goal, state.Today, doneToday: 0) ?? progression.Light(goal);
        var exercise = exercises.Get(work.ExerciseId);
        return basis with
        {
            ExerciseId = exercise.Id,
            Unit = exercise.Measure,
            PerSide = exercise.PerSide,
            Sets = work.Kind is DayKind.Build or DayKind.Spread ? basis.Sets : Math.Min(basis.Sets, work.Sets),
            Amount = work.Amount,
            Source = TargetSource.Goal,
            Goal = goal,
            Kind = work.Kind,
        };
    }

    private ExerciseTarget ForWeightGoal(ExerciseTarget basis, Goal goal, TrainingState state)
    {
        var exercise = exercises.Get(goal.ExerciseId);
        var weights = WeightsOf(exercise, state);
        var last = LoadHistory.Last(state.Records.Where(record => record.Day >= goal.CreatedDay), exercise.Id);
        basis = basis with { ExerciseId = exercise.Id, Amount = goal.Target, Goal = goal, Kind = DayKind.Build };
        if (weightProgression.Prescribe(goal, state.Today, last, weights) is { } work)
        {
            return basis with
            {
                Sets = work.Kind == DayKind.Build ? basis.Sets : Math.Min(basis.Sets, work.Sets),
                Amount = work.Amount,
                Kilograms = work.Kilograms,
                Source = TargetSource.Goal,
                Kind = work.Kind,
            };
        }

        if (last is not null)
        {
            // Trained yesterday: the same again, but less of it.
            return basis with { Sets = Math.Min(basis.Sets, LightSets), Amount = last.Done.Min(), Kilograms = last.Kilograms, Source = TargetSource.Goal, Kind = DayKind.Light };
        }

        return weights.Count == 0 ? basis : basis with { Kilograms = weights[0], Source = TargetSource.Measured };
    }

    private static ExerciseTarget WithWeight(ExerciseTarget basis, Exercise exercise, TrainingPlan plan, PlanItem item, TrainingState state)
    {
        var weights = WeightsOf(exercise, state);
        if (weights.Count == 0)
        {
            return basis; // Still possible, but without a weight there is nothing to suggest.
        }

        var last = LoadHistory.Last(state.Records, exercise.Id);
        if (!plan.IsAdaptive())
        {
            return basis with { Kilograms = (item.KnownKilograms ?? last?.Kilograms) is { } chosen ? weights.LastOrDefault(weight => weight <= chosen, weights[0]) : weights[0] };
        }

        if (item is { KnownMax: { } maximum, KnownKilograms: { } kilograms } && IsNewer(item, last?.Day))
        {
            var reserve = ReserveOfKnown * (exercise.Measure == MeasureUnit.Seconds ? SecondStep : 1);
            return Continue(LoadProgression.Start(kilograms, maximum, basis.Amount, reserve, exercise.Measure, weights), TargetSource.Known);
        }

        // How many work with it turns out in the workout.
        if (item is { KnownMax: null, KnownKilograms: { } start } && IsNewer(item, last?.Day))
        {
            return basis with { Kilograms = weights.LastOrDefault(weight => weight <= start, weights[0]), Source = TargetSource.Measured, IsOwnWeight = true };
        }

        if (last is null)
        {
            return basis with { Kilograms = weights[0], Source = TargetSource.Measured };
        }

        return state.Today.DayNumber - last.Day > DaysUntilForgotten
            ? basis with { Kilograms = weights.LastOrDefault(weight => weight <= last.Kilograms * ShareAfterBreak, weights[0]), Source = TargetSource.Measured }
            : Continue(LoadProgression.Next(last.ToSession(), basis.Amount, exercise.Measure, weights), TargetSource.History);

        ExerciseTarget Continue(NextLoad next, TargetSource source) => basis with { Amount = next.Amount, Kilograms = next.Kilograms, Source = source };
    }

    private static ExerciseTarget WithoutWeight(ExerciseTarget basis, Exercise exercise, TrainingPlan plan, PlanItem item, TrainingState state)
    {
        // A stretch does not get better by holding it longer and longer.
        if (!plan.IsAdaptive() || exercise.Category == ExerciseCategory.Yoga)
        {
            return basis;
        }

        var last = RepSession.Last(state.Records, exercise);
        if (item.KnownMax is { } maximum && IsNewer(item, last?.Day))
        {
            return basis with { Amount = RepProgression.FromMaximum(maximum), Source = TargetSource.Known };
        }

        if (last is not null && state.Today.DayNumber - last.Day <= DaysUntilForgotten)
        {
            return basis with { Amount = RepProgression.Next(last, exercise.Measure, basis.Amount), Source = TargetSource.History };
        }

        // Nobody should do jumping jacks until almost nothing is left. How it felt is enough to go on from here.
        return exercise.Category == ExerciseCategory.Cardio ? basis : basis with { Amount = GuessOf(basis), PlannedAmount = basis.Amount, Source = TargetSource.Measured };
    }

    private static bool IsNewer(PlanItem item, int? lastDay) => lastDay is null || item.KnownDay > lastDay;

    private static int GuessOf(ExerciseTarget basis) => Math.Min(basis.Amount, basis.Unit == MeasureUnit.Seconds ? MostSecondsToGuess : MostRepsToGuess);

    private static List<double> WeightsOf(Exercise exercise, TrainingState state) =>
        state.Inventory.OptionsFor(exercise.Load).Select(option => option.Kilograms).ToList();
}
