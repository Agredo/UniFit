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
using UniFit.Services.UniTracks;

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
    IWorkoutTimeEstimator estimator,
    IUniTracksLink uniTracks,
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
            EstimatedSeconds = (int)estimator.SecondsOf(workout.Steps.Zip(runner.Results, (step, done) => step with { Amount = done, PlannedAmount = null })),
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
        if (!record.IsPartial && await ApplyToGoalsAsync(workout, record, effort))
        {
            record.ReachedGoal = true;
            await log.AddAsync(record);
        }

        if (!record.IsPartial && workout.PlanId is { } planId)
        {
            await plans.WorkoutCompletedAsync(planId);
        }

        // From here on a second tap on "save" finds nothing to store.
        runner.Cancel();

        await reminders.RefreshAsync();
        await uniTracks.RefreshAsync();
        return gamification.Compare(statusBefore, await gamification.GetStatusAsync(), statistics.FindNewBests(earlier, record));
    }

    /// <returns>True when a goal was reached.</returns>
    private async Task<bool> ApplyToGoalsAsync(Workout workout, WorkoutRecord record, Effort effort)
    {
        var hasReached = false;
        foreach (var steps in workout.Steps.Where(step => step.GoalId is not null).GroupBy(step => step.GoalId!.Value))
        {
            var first = steps.First();
            var performed = PerformedSets.Of(record.Sets, exercises.Get(first.ExerciseId));
            if (performed.Count == 0)
            {
                continue;
            }

            hasReached |= await goals.ApplyAsync(steps.Key, new SessionOutcome(first.Kind ?? DayKind.Build, first.ExerciseId, first.Amount, performed.Select(set => set.Amount).ToList(), effort, time.Today())
            {
                Performed = performed,
                Reserve = first is { IsMeasuring: true, Kilograms: null } ? RepProgression.ReserveOf(first.Unit) : 0,
            });
        }

        return hasReached;
    }
}
