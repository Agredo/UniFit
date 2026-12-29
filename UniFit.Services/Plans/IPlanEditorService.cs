using UniFit.Models.Exercises;
using UniFit.Models.Plans;

namespace UniFit.Services.Plans;

/// <summary>Something large that a plan leaves out, and an exercise that would close the gap.</summary>
public sealed record PlanGap(Muscle Muscle, string ExerciseId);

/// <summary>Holds the plan that is being created or changed until it is saved.</summary>
public interface IPlanEditorService
{
    TrainingPlan Draft { get; }

    /// <summary>True when an already saved plan is being changed.</summary>
    bool IsExisting { get; }

    void StartEmpty();
    Task StartFromSuggestionAsync(PlanWish wish);

    /// <summary>Own plans are changed in place, built-in plans are copied.</summary>
    Task StartFromPlanAsync(string planId);

    /// <summary>A new empty workout with the standard settings.</summary>
    PlanWorkout CreateWorkout(int number);

    PlanItem CreateItem(string exerciseId);

    /// <summary>At least one workout needs an exercise.</summary>
    bool CanSave(IEnumerable<PlanWorkout> workouts);

    /// <summary>Saves the draft as it is, for example a suggestion that needs no changes. Returns its id.</summary>
    Task<string> SaveDraftAsync();

    /// <summary>Adds goal exercises to a plan. Built-in plans are copied for that. Returns the id.</summary>
    Task<string> SaveWithGoalsAsync(string planId, IReadOnlyList<string> exerciseIds);

    /// <returns>Null when the plan is balanced, or when it is no strength training.</returns>
    Task<PlanGap?> FindGapAsync(IReadOnlyList<PlanWorkout> workouts);

    /// <summary>Saves the draft and returns its id. Workouts without exercises are dropped.</summary>
    Task<string> SaveAsync(string name, int weeks, int daysPerWeek, bool isAdaptive, IEnumerable<PlanWorkout> workouts);
}
