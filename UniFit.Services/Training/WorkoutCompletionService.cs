using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Gamification;
using UniFit.Services.Goals;
using UniFit.Services.Plans;
using UniFit.Services.Profile;
using UniFit.Services.Reminders;
using UniFit.Services.Statistics;
using UniFit.Services.Time;

namespace UniFit.Services.Training;

public sealed class WorkoutCompletionService(
    IWorkoutLogService log,
    IGoalService goals,
    IPlanService plans,
    IReminderService reminders,
    IProfileService profiles,
    IStatisticsService statistics,
    IExerciseService exercises,
    IGamificationService gamification,
    TimeProvider time) : IWorkoutCompletionService
{
    public async Task<WorkoutReward?> CompleteAsync(IWorkoutRunner runner, Effort effort)
    {
        if (runner.Workout is not { } workout || runner.Phase != WorkoutPhase.Finished)
        {
            return null;
        }

        var earlier = await log.GetAllAsync();
        var statusBefore = await gamification.GetStatusAsync();
        var record = new WorkoutRecord
        {
            Day = time.Today().DayNumber,
            FinishedAtUnixSeconds = time.GetUtcNow().ToUnixTimeSeconds(),
            DurationSeconds = runner.ElapsedSeconds,
            GoalId = workout.GoalId,
            PlanId = workout.PlanId,
            Effort = effort,
            IsPartial = runner.Results.Count < workout.Steps.Count,
            WeeklyTarget = (await profiles.GetAsync()).WeeklyTarget,
            Sets = workout.Steps.Zip(runner.Results, (step, done) => new SetRecord
            {
                ExerciseId = step.ExerciseId,
                Unit = step.Unit,
                Prescribed = step.IsOpenEnded ? 0 : step.Amount,
                Done = done,
                Kilograms = step.Kilograms,
            }).ToList(),
        };

        await log.AddAsync(record);

        // A workout that was ended early counts for the statistics. It says nothing reliable about
        // the current level, so goals and plans stay where they are.
        if (!record.IsPartial && workout is { GoalId: { } goalId, Kind: { } kind })
        {
            var first = workout.Steps[0];
            var performed = PerformedSets.Of(record.Sets, exercises.Get(first.ExerciseId));
            var outcome = new SessionOutcome(kind, first.ExerciseId, first.Amount, performed.Select(set => set.Amount).ToList(), effort, time.Today()) { Performed = performed };
            if (await goals.ApplyAsync(goalId, outcome))
            {
                record.ReachedGoal = true;
                await log.AddAsync(record);
            }
        }

        if (!record.IsPartial && workout.PlanId is { } planId)
        {
            await plans.WorkoutCompletedAsync(planId);
        }

        // From here on a second tap on "save" finds nothing to store.
        runner.Cancel();

        await reminders.RefreshAsync();
        return gamification.Compare(statusBefore, await gamification.GetStatusAsync(), statistics.FindNewBests(earlier, record));
    }
}
