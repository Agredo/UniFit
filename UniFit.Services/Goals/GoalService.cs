using UniFit.Data.Repository;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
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

    public async Task<IReadOnlyList<GoalDay>> GetAllAsync()
    {
        var goals = (await repository.GetAllAsync<Goal>()).OrderBy(goal => goal.CreatedDay).ToList();
        if (goals.Count == 0)
        {
            return [];
        }

        var inventory = await equipment.GetInventoryAsync();
        return goals.Select(goal => goal.TargetKilograms is { } target ? WithWeight(goal, target, inventory) : WithoutWeight(goal)).ToList();
    }

    public Task<Goal?> FindAsync(Guid goalId) => repository.FindAsync<Goal>(goalId);

    public Task CreateAsync(GoalDraft draft) => repository.SaveAsync(Create(draft));

    public async Task UpdateAsync(Guid goalId, GoalDraft draft, bool hasNewLevel)
    {
        if (await repository.FindAsync<Goal>(goalId) is not { } goal)
        {
            return;
        }

        if (hasNewLevel)
        {
            // Another level means another way to the target, so the calculation starts again.
            var fresh = Create(draft);
            (fresh.Id, fresh.CreatedDay) = (goal.Id, goal.CreatedDay);
            await repository.SaveAsync(fresh);
            return;
        }

        (goal.Target, goal.TargetKilograms, goal.Pace) = (draft.Target, draft.TargetKilograms, draft.Pace);
        var isReached = goal.BestSet >= goal.Target && goal.BestKilograms >= (goal.TargetKilograms ?? 0);
        goal.ReachedDay = isReached ? goal.ReachedDay ?? time.Today().DayNumber : null;
        await repository.SaveAsync(goal);
    }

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
            ? draft.IsUnknown
                ? progression.CreateUnmeasured(draft.ExerciseId, draft.Target, draft.Pace, time.Today())
                : progression.Create(draft.ExerciseId, draft.Target, draft.CurrentMax, draft.Pace, draft.Style, time.Today())
            : weightProgression.Create(draft, time.Today());

    private GoalDay WithoutWeight(Goal goal) => new(
        goal,
        progression.Forecast(goal),
        goal.ReachedDay is not null ? 1 : Math.Clamp(goal.BestSet / (double)goal.Target, 0, 1))
    {
        Milestone = MilestoneOf(goal),
    };

    private GoalMilestone? MilestoneOf(Goal goal)
    {
        if (goal.ReachedDay is not null || Milestones.Next(goal.BestSet, goal.Target, exercises.Get(goal.ExerciseId).Measure) is not { } amount)
        {
            return null;
        }

        return new GoalMilestone(amount, progression.Forecast(new Goal
        {
            ExerciseId = goal.ExerciseId,
            TrainingExerciseId = goal.TrainingExerciseId,
            Target = amount,
            Pace = goal.Pace,
            Style = goal.Style,
            StartMax = goal.StartMax,
            EstimatedMax = goal.EstimatedMax,
            BestSet = goal.BestSet,
            LastBuildDay = goal.LastBuildDay,
            TestDue = goal.TestDue,
        }));
    }

    private GoalDay WithWeight(Goal goal, double target, Inventory inventory)
    {
        var load = exercises.Get(goal.ExerciseId).Load;
        var weights = inventory.OptionsFor(load).Select(option => option.Kilograms).ToList();
        return new GoalDay(
            goal,
            weightProgression.Forecast(goal),
            weightProgression.ProgressOf(goal),
            NextWeight(target, load, inventory),
            weights.Count > 0 && weights[^1] < target ? weights[^1] : null);
    }

    private static double NextWeight(double target, LoadKind load, Inventory inventory) =>
        inventory.OptionsFor(load).FirstOrDefault(option => option.Kilograms > target)?.Kilograms ?? CommonWeights.Above(target, load);

    /// <summary>Both sides are logged on their own, but the target means one side.</summary>
    private async Task<int> DoneAsync(Goal goal, DateOnly day)
    {
        var done = await log.GetDoneAsync(day, goal.TrainingExerciseId);
        return exercises.Get(goal.TrainingExerciseId).PerSide ? done / Sides : done;
    }
}
