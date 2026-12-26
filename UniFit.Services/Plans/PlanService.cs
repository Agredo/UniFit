using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Plans;

public sealed class PlanService(
    IContentCatalog content,
    IRepository repository,
    IWorkoutFactory workouts,
    TimeProvider time) : IPlanService
{
    private const int SecondsPerRep = 3;

    public IReadOnlyList<TrainingPlan> GetPlans(PlanCategory? category) =>
        content.Plans.Where(plan => category is null || plan.Category == category).OrderBy(plan => plan.Level).ToList();

    public TrainingPlan? Find(string id) => content.Plans.FirstOrDefault(plan => plan.Id == id);

    public async Task<ActivePlanDay?> GetActiveAsync()
    {
        if (await FindStateAsync() is not { } state || Find(state.PlanId) is not { } plan)
        {
            return null;
        }

        // Progress follows completed workouts, not the calendar: a missed week does not raise the load.
        var week = state.CompletedWorkouts / plan.DaysPerWeek;
        var next = plan.Workouts[state.CompletedWorkouts % plan.Workouts.Count];
        return new ActivePlanDay(
            plan,
            state,
            workouts.FromPlan(plan, next, week),
            Math.Min(week + 1, plan.Weeks),
            state.LastWorkoutDay == time.Today().DayNumber,
            week >= plan.Weeks);
    }

    public async Task ActivateAsync(string planId)
    {
        await DeactivateAsync();
        await repository.SaveAsync(new ActivePlan { PlanId = planId, StartedDay = time.Today().DayNumber });
    }

    public async Task DeactivateAsync()
    {
        foreach (var state in await repository.GetAllAsync<ActivePlan>())
        {
            await repository.DeleteAsync<ActivePlan>(state.Id);
        }
    }

    public async Task WorkoutCompletedAsync(string planId)
    {
        if (await FindStateAsync() is { } state && state.PlanId == planId)
        {
            state.CompletedWorkouts++;
            state.LastWorkoutDay = time.Today().DayNumber;
            await repository.SaveAsync(state);
        }
    }

    public int EstimateMinutes(Workout workout) =>
        Math.Max(1, (int)Math.Round(workout.Steps.Sum(step =>
            step.RestAfterSeconds + (step.Unit == MeasureUnit.Seconds ? step.Amount : step.Amount * SecondsPerRep)) / 60d));

    private async Task<ActivePlan?> FindStateAsync() => (await repository.GetAllAsync<ActivePlan>()).FirstOrDefault();
}
