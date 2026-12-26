using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Goals;
using UniFit.Services.Plans;
using UniFit.Services.Reminders;
using UniFit.Services.Time;

namespace UniFit.Services.Training;

public sealed class WorkoutCompletionService(
    IWorkoutLogService log,
    IGoalService goals,
    IPlanService plans,
    IReminderService reminders,
    TimeProvider time) : IWorkoutCompletionService
{
    public async Task CompleteAsync(IWorkoutRunner runner, Effort effort)
    {
        if (runner.Workout is not { } workout || runner.Phase != WorkoutPhase.Finished)
        {
            return;
        }

        var record = new WorkoutRecord
        {
            Day = time.Today().DayNumber,
            FinishedAtUnixSeconds = time.GetUtcNow().ToUnixTimeSeconds(),
            DurationSeconds = runner.ElapsedSeconds,
            GoalId = workout.GoalId,
            PlanId = workout.PlanId,
            Sets = workout.Steps.Zip(runner.Results, (step, done) => new SetRecord
            {
                ExerciseId = step.ExerciseId,
                Unit = step.Unit,
                Prescribed = step.IsOpenEnded ? 0 : step.Amount,
                Done = done,
            }).ToList(),
        };

        await log.AddAsync(record);

        if (workout is { GoalId: { } goalId, Kind: { } kind })
        {
            var outcome = new SessionOutcome(kind, workout.Steps[0].ExerciseId, workout.Steps[0].Amount, runner.Results.ToList(), effort, time.Today());
            await goals.ApplyAsync(goalId, outcome);
        }

        if (workout.PlanId is { } planId)
        {
            await plans.WorkoutCompletedAsync(planId);
        }

        // From here on a second tap on "save" finds nothing to store.
        runner.Cancel();

        await reminders.RefreshAsync();
    }
}
