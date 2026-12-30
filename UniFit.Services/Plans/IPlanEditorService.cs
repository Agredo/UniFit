using UniFit.Models.Exercises;
using UniFit.Models.Plans;

namespace UniFit.Services.Plans;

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

    /// <summary>Saves the draft and returns its id. Workouts without exercises are dropped.</summary>
    Task<string> SaveAsync(string name, int weeks, int daysPerWeek, bool isAdaptive, IEnumerable<PlanWorkout> workouts);
}
