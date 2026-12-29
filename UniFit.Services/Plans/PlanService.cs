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
    TimeProvider time) : IPlanService
{
    private const int SecondsPerRep = 3;
    private const string UserPlanPrefix = "user-";

    public async Task<IReadOnlyList<TrainingPlan>> GetPlansAsync() =>
        [.. (await repository.GetAllAsync<UserPlan>()).Select(entry => entry.Plan), .. content.Plans.OrderBy(plan => plan.Level)];

    public async Task<TrainingPlan?> FindAsync(string id) =>
        UserPlanId(id) is { } key
            ? (await repository.FindAsync<UserPlan>(key))?.Plan
            : content.Plans.FirstOrDefault(plan => plan.Id == id);

    public bool IsUserPlan(string id) => UserPlanId(id) is not null;

    public async Task<string> SaveUserPlanAsync(TrainingPlan plan)
    {
        var key = UserPlanId(plan.Id) ?? Guid.NewGuid();
        plan.Id = $"{UserPlanPrefix}{key:N}";
        await repository.SaveAsync(new UserPlan { Id = key, Plan = plan });
        return plan.Id;
    }

    public async Task DeleteUserPlanAsync(string id)
    {
        if (UserPlanId(id) is not { } key)
        {
            return;
        }

        if ((await FindStateAsync())?.PlanId == id)
        {
            await DeactivateAsync();
        }

        await repository.DeleteAsync<UserPlan>(key);
    }

    public async Task<ActivePlanDay?> GetActiveAsync()
    {
        if (await FindStateAsync() is not { } state || await FindAsync(state.PlanId) is not { } plan)
        {
            return null;
        }

        // Progress follows completed workouts, not the calendar: a missed week does not lose anything.
        var week = state.CompletedWorkouts / plan.DaysPerWeek;
        var next = plan.Workouts[state.CompletedWorkouts % plan.Workouts.Count];
        return new ActivePlanDay(
            plan,
            state,
            next,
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

    public async Task ContinueWithAsync(string planId)
    {
        if (await FindStateAsync() is { } state && state.PlanId != planId)
        {
            state.PlanId = planId;
            await repository.SaveAsync(state);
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
        Math.Max(1, (int)Math.Round(EstimateSeconds(workout) / 60));

    public double EstimateSeconds(Workout workout) =>
        workout.Steps.Sum(step => step.RestAfterSeconds + (step.Amount * (step.Unit == MeasureUnit.Seconds ? 1d : SecondsPerRep)));

    private static Guid? UserPlanId(string id) =>
        id.StartsWith(UserPlanPrefix, StringComparison.Ordinal) && Guid.TryParse(id.AsSpan(UserPlanPrefix.Length), out var key) ? key : null;

    private async Task<ActivePlan?> FindStateAsync() => (await repository.GetAllAsync<ActivePlan>()).FirstOrDefault();
}
