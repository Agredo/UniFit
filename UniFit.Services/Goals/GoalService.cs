using UniFit.Data.Repository;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Goals;

public sealed class GoalService(
    IRepository repository,
    IProgressionService progression,
    IWeightProgressionService weightProgression,
    IWorkoutLogService log,
    IEquipmentService equipment,
    IExerciseService exercises,
    TimeProvider time) : IGoalService
{
    private const int Sides = 2;

    public async Task<IReadOnlyList<GoalDay>> GetTodayAsync()
    {
        var goals = (await repository.GetAllAsync<Goal>()).OrderBy(goal => goal.CreatedDay).ToList();
        if (goals.Count == 0)
        {
            return [];
        }

        var today = time.Today();
        var inventory = await equipment.GetInventoryAsync();
        var records = await log.GetAllAsync();
        var result = new List<GoalDay>();
        foreach (var goal in goals)
        {
            result.Add(goal.TargetKilograms is { } target ? WithWeight(goal, target, today, inventory, records) : await WithoutWeightAsync(goal, today));
        }

        return result;
    }

    public Task CreateAsync(GoalDraft draft) => repository.SaveAsync(Create(draft));

    public GoalForecast Preview(GoalDraft draft)
    {
        var goal = Create(draft);
        return goal.TargetKilograms is null ? progression.Forecast(goal) : weightProgression.Forecast(goal);
    }

    public async Task<bool> ApplyAsync(Guid goalId, SessionOutcome outcome)
    {
        if (await repository.FindAsync<Goal>(goalId) is not { } goal)
        {
            return false;
        }

        var wasReached = goal.ReachedDay is not null;
        if (goal.TargetKilograms is not null)
        {
            weightProgression.Apply(goal, outcome);
        }
        else
        {
            progression.Apply(goal, outcome);
            if (goal.Style == GoalStyle.Distributed
                && outcome.ExerciseId == goal.ExerciseId
                && await DoneAsync(goal, outcome.Day) >= goal.Target)
            {
                progression.MarkReached(goal, outcome.Day);
            }
        }

        await repository.SaveAsync(goal);
        return !wasReached && goal.ReachedDay is not null;
    }

    public async Task RaiseTargetAsync(Guid goalId)
    {
        if (await repository.FindAsync<Goal>(goalId) is not { } goal)
        {
            return;
        }

        if (goal.TargetKilograms is { } target)
        {
            weightProgression.RaiseTarget(goal, NextWeight(target, exercises.Get(goal.ExerciseId).Load, await equipment.GetInventoryAsync()));
        }
        else
        {
            progression.RaiseTarget(goal, progression.SuggestNextTarget(goal));
        }

        await repository.SaveAsync(goal);
    }

    public int SuggestNextTarget(Goal goal) => progression.SuggestNextTarget(goal);

    public Task DeleteAsync(Guid goalId) => repository.DeleteAsync<Goal>(goalId);

    private Goal Create(GoalDraft draft) =>
        exercises.Get(draft.ExerciseId).Load == LoadKind.None
            ? progression.Create(draft.ExerciseId, draft.Target, draft.CurrentMax, draft.Pace, draft.Style, time.Today())
            : weightProgression.Create(draft, time.Today());

    private async Task<GoalDay> WithoutWeightAsync(Goal goal, DateOnly today) => new(
        goal,
        progression.Prescribe(goal, today, await DoneAsync(goal, today)),
        progression.Forecast(goal),
        goal.ReachedDay is not null ? 1 : Math.Clamp(goal.BestSet / (double)goal.Target, 0, 1));

    private GoalDay WithWeight(Goal goal, double target, DateOnly today, Inventory inventory, IEnumerable<WorkoutRecord> records)
    {
        // Sessions from plans count as well. The muscles do not care where the work came from.
        var load = exercises.Get(goal.ExerciseId).Load;
        var last = LoadHistory.Last(records.Where(record => record.Day >= goal.CreatedDay), goal.ExerciseId);
        var weights = inventory.OptionsFor(load).Select(option => option.Kilograms).ToList();
        var work = weightProgression.Prescribe(goal, today, last, weights);
        return new GoalDay(
            goal,
            work,
            weightProgression.Forecast(goal),
            weightProgression.ProgressOf(goal),
            IsRestDay: work is null && last?.Day != today.DayNumber,
            NextWeight(target, load, inventory),
            weights.Count > 0 && weights[^1] < target ? weights[^1] : null);
    }

    private static double NextWeight(double target, LoadKind load, Inventory inventory) =>
        inventory.OptionsFor(load).FirstOrDefault(option => option.Kilograms > target)?.Kilograms ?? CommonWeights.Above(target, load);

    /// <summary>Both sides are logged on their own, but the target means one side.</summary>
    private async Task<int> DoneAsync(Goal goal, DateOnly day)
    {
        var done = await log.GetDoneAsync(day, goal.TrainingExerciseId, goal.Id);
        return exercises.Get(goal.TrainingExerciseId).PerSide ? done / Sides : done;
    }
}
