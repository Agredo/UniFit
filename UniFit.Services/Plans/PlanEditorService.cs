using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;

namespace UniFit.Services.Plans;

public sealed class PlanEditorService(
    IPlanService plans,
    IPlanSuggestionService suggestions,
    IExerciseService exercises,
    IEquipmentService equipment,
    ILocalizationService localization) : IPlanEditorService
{
    private const int DefaultIncreasePercent = 5;

    // A suggested or copied plan already has a category. Only an empty one gets it from its exercises.
    private bool derivesCategory;

    public TrainingPlan Draft { get; private set; } = new();

    public bool IsExisting => plans.IsUserPlan(Draft.Id);

    public void StartEmpty()
    {
        derivesCategory = true;
        Draft = new TrainingPlan
        {
            Name = { [LocalizationService.AnyLanguage] = localization["Editor_DefaultName"] },
            Weeks = 6,
            DaysPerWeek = 3,
            WeeklyIncreasePercent = DefaultIncreasePercent,
            Workouts = [CreateWorkout(1)],
        };
    }

    public async Task StartFromSuggestionAsync(PlanWish wish)
    {
        derivesCategory = false;
        Draft = suggestions.Suggest(wish, await equipment.GetInventoryAsync());
    }

    public async Task StartFromPlanAsync(string planId)
    {
        if (await plans.FindAsync(planId) is not { } source)
        {
            StartEmpty();
            return;
        }

        derivesCategory = false;
        var isOwn = plans.IsUserPlan(planId);
        var name = localization.Pick(source.Name) ?? planId;
        Draft = new TrainingPlan
        {
            Id = isOwn ? source.Id : string.Empty,
            Name = { [LocalizationService.AnyLanguage] = isOwn ? name : localization.Format("Editor_CopyName", name) },
            Category = source.Category,
            Weeks = source.Weeks,
            DaysPerWeek = source.DaysPerWeek,
            WeeklyIncreasePercent = source.WeeklyIncreasePercent,
            Workouts = source.Workouts.Select(Copy).ToList(),
        };
    }

    public PlanWorkout CreateWorkout(int number) => new()
    {
        Name = { [LocalizationService.AnyLanguage] = localization.Format("Editor_WorkoutName", number) },
        Rounds = 3,
        RestSeconds = 60,
    };

    public PlanItem CreateItem(string exerciseId) => new()
    {
        ExerciseId = exerciseId,
        Amount = exercises.Get(exerciseId) switch
        {
            { Measure: MeasureUnit.Seconds } => 30,
            { Load: not LoadKind.None } => 8,
            _ => 10,
        },
    };

    public bool CanSave(IEnumerable<PlanWorkout> workouts) => workouts.Any(workout => workout.Items.Count > 0);

    public async Task<string> SaveAsync(string name, int weeks, int daysPerWeek, bool increaseWeekly, IEnumerable<PlanWorkout> workouts)
    {
        var filled = workouts.Where(workout => workout.Items.Count > 0).ToList();
        if (filled.Count == 0)
        {
            throw new InvalidOperationException("A plan needs at least one exercise.");
        }

        var used = filled.SelectMany(workout => workout.Items).Select(item => exercises.Get(item.ExerciseId)).ToList();
        Draft.Name = new() { [LocalizationService.AnyLanguage] = string.IsNullOrWhiteSpace(name) ? localization["Editor_DefaultName"] : name.Trim() };
        Draft.Weeks = Math.Max(1, weeks);
        Draft.DaysPerWeek = Math.Clamp(daysPerWeek, 1, 7);
        Draft.WeeklyIncreasePercent = increaseWeekly ? Math.Max(Draft.WeeklyIncreasePercent, DefaultIncreasePercent) : 0;
        Draft.Workouts = filled;
        Draft.Level = used.Max(exercise => exercise.Level);
        if (derivesCategory)
        {
            Draft.Category = used
                .GroupBy(exercise => CategoryOf(exercise.Category))
                .OrderByDescending(group => group.Count())
                .First().Key;
        }

        return await plans.SaveUserPlanAsync(Draft);
    }

    private PlanWorkout Copy(PlanWorkout source) => new()
    {
        Name = { [LocalizationService.AnyLanguage] = localization.Pick(source.Name) ?? string.Empty },
        Rounds = source.Rounds,
        RestSeconds = source.RestSeconds,
        Items = source.Items.Select(item => new PlanItem { ExerciseId = item.ExerciseId, Amount = item.Amount }).ToList(),
    };

    private static PlanCategory CategoryOf(ExerciseCategory category) => category switch
    {
        ExerciseCategory.Core => PlanCategory.Core,
        ExerciseCategory.Legs => PlanCategory.Legs,
        ExerciseCategory.Cardio => PlanCategory.Cardio,
        ExerciseCategory.Yoga => PlanCategory.Yoga,
        ExerciseCategory.Pilates => PlanCategory.Pilates,
        _ => PlanCategory.Strength,
    };
}
