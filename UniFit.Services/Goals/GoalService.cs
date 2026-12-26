using UniFit.Data.Repository;
using UniFit.Models.Goals;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Goals;

public sealed class GoalService(
    IRepository repository,
    IProgressionService progression,
    IWorkoutLogService log,
    TimeProvider time) : IGoalService
{
    public async Task<IReadOnlyList<GoalDay>> GetTodayAsync()
    {
        var today = time.Today();
        var result = new List<GoalDay>();
        foreach (var goal in (await repository.GetAllAsync<Goal>()).OrderBy(goal => goal.CreatedDay))
        {
            var done = await log.GetDoneAsync(today, goal.TrainingExerciseId, goal.Id);
            result.Add(new GoalDay(goal, progression.Prescribe(goal, today, done), done, progression.Forecast(goal)));
        }

        return result;
    }

    public Task CreateAsync(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style) =>
        repository.SaveAsync(progression.Create(exerciseId, target, currentMax, pace, style, time.Today()));

    public GoalForecast Preview(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style) =>
        progression.Forecast(progression.Create(exerciseId, target, currentMax, pace, style, time.Today()));

    public async Task<bool> ApplyAsync(Guid goalId, SessionOutcome outcome)
    {
        if (await repository.FindAsync<Goal>(goalId) is not { } goal)
        {
            return false;
        }

        var wasReached = goal.ReachedDay is not null;

        progression.Apply(goal, outcome);

        if (goal.Style == GoalStyle.Distributed
            && outcome.ExerciseId == goal.ExerciseId
            && await log.GetDoneAsync(outcome.Day, goal.ExerciseId, goal.Id) >= goal.Target)
        {
            progression.MarkReached(goal, outcome.Day);
        }

        await repository.SaveAsync(goal);
        return !wasReached && goal.ReachedDay is not null;
    }

    public async Task RaiseTargetAsync(Guid goalId)
    {
        if (await repository.FindAsync<Goal>(goalId) is { } goal)
        {
            progression.RaiseTarget(goal, progression.SuggestNextTarget(goal));
            await repository.SaveAsync(goal);
        }
    }

    public int SuggestNextTarget(Goal goal) => progression.SuggestNextTarget(goal);

    public Task DeleteAsync(Guid goalId) => repository.DeleteAsync<Goal>(goalId);
}
