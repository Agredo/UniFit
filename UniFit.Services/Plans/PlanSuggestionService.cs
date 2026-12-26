using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Localization;
using UniFit.Services.Training;

namespace UniFit.Services.Plans;

/// <summary>
/// Fills a list of slots, one per muscle group, with exercises that match the user's level. Repetitions,
/// breaks and the weekly increase are the same careful rules of thumb as in the built-in plans.
/// </summary>
public sealed class PlanSuggestionService(
    IContentCatalog content,
    IWorkoutFactory workouts,
    IPlanService plans,
    IDisplayTextService texts,
    ILocalizationService localization) : IPlanSuggestionService
{
    private const int Weeks = 6;
    private const int MinimumItems = 3;
    private const int MaximumRounds = 5;
    private const int SplitFromDays = 4;
    private const int GoodMobility = 4;
    private const int RepsWithWeight = 8;
    private const int SecondsWithWeight = 30;
    private const int RestWithWeight = 90;

    private static readonly int[] RepsByReserve = [10, 14, 18];
    private static readonly int[] SecondsByReserve = [25, 35, 45];

    private delegate bool Slot(Exercise exercise);

    private static readonly Slot Push = e => IsUpper(e, Muscle.Chest) || IsUpper(e, Muscle.Shoulders);
    private static readonly Slot Pull = e => IsUpper(e, Muscle.Lats) || IsUpper(e, Muscle.UpperBack);
    private static readonly Slot Arms = e => IsUpper(e, Muscle.Biceps) || IsUpper(e, Muscle.Triceps) && !Push(e);
    private static readonly Slot Quads = e => e.Category == ExerciseCategory.Legs && e.PrimaryMuscles.Contains(Muscle.Quads);
    private static readonly Slot Glutes = e => e.Category == ExerciseCategory.Legs && e.PrimaryMuscles.Contains(Muscle.Glutes);
    private static readonly Slot Hips = e => e.PrimaryMuscles.Contains(Muscle.Abductors) || e.PrimaryMuscles.Contains(Muscle.Calves) && e.Category == ExerciseCategory.Legs;
    private static readonly Slot Abs = e => e.Category == ExerciseCategory.Core && e.PrimaryMuscles.Contains(Muscle.Abs);
    private static readonly Slot Obliques = e => e.Category == ExerciseCategory.Core && e.PrimaryMuscles.Contains(Muscle.Obliques);
    private static readonly Slot Back = e => e.Category == ExerciseCategory.Core && e.PrimaryMuscles.Contains(Muscle.LowerBack);
    private static readonly Slot Cardio = e => e.Category == ExerciseCategory.Cardio;
    private static readonly Slot Yoga = e => e.Category == ExerciseCategory.Yoga;
    private static readonly Slot Pilates = e => e.Category == ExerciseCategory.Pilates;
    private static readonly Slot Mobility = e => e.Rating.Mobility >= GoodMobility;

    /// <summary>Beginners have fewer exercises per muscle group. Empty slots are filled from here.</summary>
    private static readonly Slot[] Fallback = [Abs, Back, Glutes, Quads, Push];

    public TrainingPlan Suggest(PlanWish wish, Inventory inventory)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wish.DaysPerWeek, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(wish.MinutesPerWorkout, 1);

        var isCalm = wish.Focus is PlanCategory.Yoga or PlanCategory.Mobility;
        var plan = new TrainingPlan
        {
            Category = wish.Focus,
            Level = Math.Clamp(wish.Level, 1, 3),
            Weeks = Weeks,
            DaysPerWeek = Math.Min(wish.DaysPerWeek, 7),
            WeeklyIncreasePercent = isCalm ? 0 : 5,
        };
        plan.Name[LocalizationService.AnyLanguage] = localization.Format("Suggestion_Name", texts.Category(wish.Focus));

        var usable = content.Exercises
            .Where(e => wish.UseWeights ? inventory.CanDo(e) : e.Load == LoadKind.None && e.Needs.Count == 0)
            .ToList();
        var used = new HashSet<string>();
        var days = SlotsFor(wish);
        for (var day = 0; day < days.Count; day++)
        {
            var workout = new PlanWorkout { RestSeconds = RestFor(wish, isCalm) };
            workout.Name[LocalizationService.AnyLanguage] = localization.Format("Editor_WorkoutName", day + 1);
            foreach (var slot in days[day].Concat(Fallback))
            {
                if (workout.Items.Count >= days[day].Length)
                {
                    break;
                }

                if (Choose(usable, slot, plan.Level, used, workout) is { } exercise)
                {
                    used.Add(exercise.Id);
                    workout.Items.Add(new PlanItem { ExerciseId = exercise.Id, Amount = AmountFor(exercise, plan.Level) });
                }
            }

            FitIntoTime(plan, workout, wish.MinutesPerWorkout);
            plan.Workouts.Add(workout);
        }

        return plan;
    }

    /// <summary>From four strength days on, upper and lower body alternate so that muscles get a day off.</summary>
    private static IReadOnlyList<Slot[]> SlotsFor(PlanWish wish) => wish.Focus switch
    {
        PlanCategory.Strength when wish is { UseWeights: true, DaysPerWeek: >= SplitFromDays } => [[Push, Pull, Push, Pull, Arms, Arms], [Quads, Glutes, Quads, Glutes, Hips]],
        PlanCategory.Strength when wish.UseWeights => [[Quads, Push, Pull, Glutes, Push, Arms], [Glutes, Pull, Push, Quads, Arms, Abs]],
        PlanCategory.Strength when wish.DaysPerWeek >= SplitFromDays => [[Push, Abs, Push, Back, Abs], [Quads, Glutes, Hips, Glutes, Hips]],
        PlanCategory.Strength => [[Push, Quads, Abs, Glutes, Back, Push], [Quads, Push, Glutes, Obliques, Back, Hips]],
        PlanCategory.Core => [[Abs, Obliques, Back, Abs, Glutes], [Abs, Back, Obliques, Abs, Glutes]],
        PlanCategory.Legs => [[Quads, Glutes, Hips, Glutes, Abs], [Glutes, Quads, Hips, Quads, Obliques]],
        PlanCategory.Cardio => [[Cardio, Quads, Cardio, Abs, Cardio], [Cardio, Push, Cardio, Quads, Cardio]],
        PlanCategory.Pilates => [[Pilates, Abs, Pilates, Glutes, Pilates, Mobility], [Pilates, Back, Pilates, Obliques, Mobility]],
        PlanCategory.Yoga => [[Yoga, Yoga, Yoga, Yoga, Yoga, Yoga]],
        _ => [[Mobility, Mobility, Mobility, Mobility, Mobility]],
    };

    /// <summary>The hardest exercise the level allows. Unused ones come first, so the days differ, then the ones with weights.</summary>
    private static Exercise? Choose(IEnumerable<Exercise> usable, Slot slot, int level, HashSet<string> used, PlanWorkout workout) =>
        usable
            .Where(e => slot(e) && e.Level <= level && workout.Items.All(item => item.ExerciseId != e.Id))
            .OrderBy(e => used.Contains(e.Id))
            .ThenByDescending(e => e.Load != LoadKind.None)
            .ThenByDescending(e => e.Level)
            .FirstOrDefault();

    private static bool IsUpper(Exercise exercise, Muscle muscle) =>
        exercise.Category == ExerciseCategory.UpperBody && exercise.PrimaryMuscles.Contains(muscle);

    private static int AmountFor(Exercise exercise, int level)
    {
        if (exercise.Load != LoadKind.None)
        {
            return exercise.Measure == MeasureUnit.Seconds ? SecondsWithWeight : RepsWithWeight;
        }

        var reserve = level - exercise.Level;
        return exercise.Category == ExerciseCategory.Yoga
            ? 40
            : exercise.Measure == MeasureUnit.Seconds ? SecondsByReserve[reserve] : RepsByReserve[reserve];
    }

    private static int RestFor(PlanWish wish, bool isCalm) =>
        isCalm ? 5 : wish is { UseWeights: true, Focus: PlanCategory.Strength or PlanCategory.Legs } ? RestWithWeight : wish.Focus is PlanCategory.Cardio or PlanCategory.Pilates ? 30 : wish.Level == 1 ? 60 : 45;

    private void FitIntoTime(TrainingPlan plan, PlanWorkout workout, int minutes)
    {
        workout.Rounds = 1;
        while (workout.Items.Count > MinimumItems && Minutes() > minutes)
        {
            workout.Items.RemoveAt(workout.Items.Count - 1);
        }

        while (workout.Rounds < MaximumRounds)
        {
            workout.Rounds++;
            if (Minutes() > minutes)
            {
                workout.Rounds--;
                return;
            }
        }

        int Minutes() => plans.EstimateMinutes(workouts.FromPlan(plan, workout, week: 0));
    }
}
