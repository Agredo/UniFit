using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Models.Training;
using UniFit.Services.Equipment;
using UniFit.Services.Localization;
using UniFit.Services.Statistics;
using UniFit.Services.Training;

namespace UniFit.Services.Plans;

/// <summary>
/// Fills a list of slots, one per muscle group, with exercises that match the user's level. Repetitions,
/// breaks and the weekly increase are the same careful rules of thumb as in the built-in plans.
/// </summary>
public sealed class PlanSuggestionService(
    IContentCatalog content,
    IWorkoutFactory workouts,
    IWorkoutTimeEstimator estimator,
    IDisplayTextService texts,
    ILocalizationService localization) : IPlanSuggestionService
{
    private const int Weeks = 6;
    private const int MinimumItems = 3;
    private const int MaximumRounds = 5;
    private const int SplitFromDays = 4;
    private const int MaximumGoals = 3;
    private const int MaximumFocuses = 3;
    private const int MixedWorkouts = 2;
    private const int MaximumMixedItems = 6;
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

    public TrainingPlan Suggest(PlanWish wish, Inventory inventory, IReadOnlyList<WorkoutRecord>? records = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(wish.DaysPerWeek, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(wish.MinutesPerWorkout, 1);

        IReadOnlyList<PlanCategory> focuses = [.. wish.MoreFocuses.Prepend(wish.Focus).Distinct()];
        var plan = new TrainingPlan
        {
            Category = wish.Focus,
            Level = Math.Clamp(wish.Level, 1, 3),
            Weeks = Weeks,
            DaysPerWeek = Math.Min(wish.DaysPerWeek, 7),
            WeeklyIncreasePercent = focuses.All(IsCalm) && wish.GoalExerciseIds.Count == 0 ? 0 : 5,
        };
        plan.Name[LocalizationService.AnyLanguage] = localization.Format("Suggestion_Name", string.Join(", ", focuses.Select(focus => texts.Category(focus))));

        var usable = content.Exercises
            .Where(e => wish.UseWeights ? inventory.CanDo(e) : e.Load == LoadKind.None && e.Needs.Count == 0)
            .ToList();
        var goals = wish.GoalExerciseIds.Select(id => content.Exercises.First(e => e.Id == id)).ToList();
        var used = new HashSet<string>(wish.GoalExerciseIds);
        var days = DaysOf(wish, plan.DaysPerWeek, focuses);
        for (var day = 0; day < days.Count; day++)
        {
            var workout = new PlanWorkout { RestSeconds = days[day].Focuses.Max(focus => RestFor(wish, focus)) };
            workout.Name[LocalizationService.AnyLanguage] = localization.Format("Editor_WorkoutName", day + 1);

            // Goals come first, while the muscles are fresh. With many goals the workouts take turns.
            var today = goals.Count <= MaximumGoals ? goals : Enumerable.Range(day * MaximumGoals, MaximumGoals).Select(index => goals[index % goals.Count]).Distinct().ToList();
            workout.Items.AddRange(today.Select(goal => new PlanItem { ExerciseId = goal.Id, Amount = AmountFor(goal, plan.Level) }));

            var slots = Without(days[day].Slots, today);
            var size = Math.Max(MinimumItems, workout.Items.Count + slots.Count);
            foreach (var slot in slots.Concat(Fallback))
            {
                if (workout.Items.Count >= size)
                {
                    break;
                }

                if (Choose(usable, slot, plan.Level, used, workout) is { } exercise)
                {
                    used.Add(exercise.Id);
                    workout.Items.Add(new PlanItem { ExerciseId = exercise.Id, Amount = AmountFor(exercise, plan.Level) });
                }
            }

            FitIntoTime(plan, workout, wish.MinutesPerWorkout, records ?? []);
            plan.Workouts.Add(workout);
        }

        return plan;
    }

    public IReadOnlyList<PlanCategory> FocusesOf(IEnumerable<string> exerciseIds) =>
        exerciseIds.Select(id => content.Exercises.First(e => e.Id == id).Category switch
        {
            ExerciseCategory.Core => PlanCategory.Core,
            ExerciseCategory.Legs => PlanCategory.Legs,
            ExerciseCategory.Cardio => PlanCategory.Cardio,
            _ => PlanCategory.Strength,
        }).Distinct().Take(MaximumFocuses).ToList();

    public string? ExerciseFor(IReadOnlyCollection<Muscle> muscles, int level, Inventory inventory, IReadOnlySet<string> used) =>
        content.Exercises
            .Where(e => ExerciseEffort.IsStrength(e.Category) && !used.Contains(e.Id) && e.Level <= level && inventory.CanDo(e))
            .Where(e => e.PrimaryMuscles.Concat(e.SecondaryMuscles).Any(muscles.Contains))
            .OrderByDescending(e => e.PrimaryMuscles.Count(muscles.Contains))
            .ThenByDescending(e => e.Load != LoadKind.None)
            .ThenByDescending(e => e.SecondaryMuscles.Count(muscles.Contains))
            .ThenByDescending(e => e.Level)
            .FirstOrDefault()?.Id;

    /// <summary>With enough days every focus gets workouts of its own. With few days they share each workout.</summary>
    private static List<(IReadOnlyList<PlanCategory> Focuses, IReadOnlyList<Slot> Slots)> DaysOf(PlanWish wish, int daysPerWeek, IReadOnlyList<PlanCategory> focuses)
    {
        if (focuses.Count == 1)
        {
            return SlotsFor(wish, wish.Focus, daysPerWeek).Select(slots => (focuses, (IReadOnlyList<Slot>)slots)).ToList();
        }

        if (daysPerWeek > focuses.Count)
        {
            return Enumerable.Range(0, daysPerWeek).Select(day =>
            {
                var focus = focuses[day % focuses.Count];
                var templates = SlotsFor(wish, focus, daysPerWeek / focuses.Count);
                return ((IReadOnlyList<PlanCategory>)[focus], (IReadOnlyList<Slot>)templates[day / focuses.Count % templates.Count]);
            }).ToList();
        }

        return Enumerable.Range(0, MixedWorkouts).Select(day =>
        {
            var templates = focuses.Select(focus => SlotsFor(wish, focus, daysPerWeek)).Select(all => all[day % all.Count]).ToList();
            var mixed = Enumerable.Range(0, templates.Max(slots => slots.Length)).SelectMany(index => templates.Where(slots => index < slots.Length).Select(slots => slots[index]));
            return (focuses, (IReadOnlyList<Slot>)mixed.Take(MaximumMixedItems).ToList());
        }).ToList();
    }

    /// <summary>A goal already fills the slot of its muscles.</summary>
    private static List<Slot> Without(IReadOnlyList<Slot> slots, IEnumerable<Exercise> goals)
    {
        var rest = slots.ToList();
        foreach (var goal in goals)
        {
            var index = rest.FindIndex(slot => slot(goal));
            rest.RemoveAt(index >= 0 ? index : rest.Count - 1);
            if (rest.Count == 0)
            {
                break;
            }
        }

        return rest;
    }

    private static bool IsCalm(PlanCategory focus) => focus is PlanCategory.Yoga or PlanCategory.Mobility;

    /// <summary>From four strength days on, upper and lower body alternate so that muscles get a day off.</summary>
    private static IReadOnlyList<Slot[]> SlotsFor(PlanWish wish, PlanCategory focus, int days) => focus switch
    {
        PlanCategory.Strength when wish.UseWeights && days >= SplitFromDays => [[Push, Pull, Push, Pull, Arms, Arms], [Quads, Glutes, Quads, Glutes, Hips]],
        PlanCategory.Strength when wish.UseWeights => [[Quads, Push, Pull, Glutes, Push, Arms], [Glutes, Pull, Push, Quads, Arms, Abs]],
        PlanCategory.Strength when days >= SplitFromDays => [[Push, Abs, Push, Back, Abs], [Quads, Glutes, Hips, Glutes, Hips]],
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

        var reserve = Math.Clamp(level - exercise.Level, 0, RepsByReserve.Length - 1);
        return exercise.Category == ExerciseCategory.Yoga
            ? 40
            : exercise.Measure == MeasureUnit.Seconds ? SecondsByReserve[reserve] : RepsByReserve[reserve];
    }

    private static int RestFor(PlanWish wish, PlanCategory focus) => focus switch
    {
        PlanCategory.Yoga or PlanCategory.Mobility => 5,
        PlanCategory.Strength or PlanCategory.Legs when wish.UseWeights => RestWithWeight,
        PlanCategory.Cardio or PlanCategory.Pilates => 30,
        _ => wish.Level == 1 ? 60 : 45,
    };

    private void FitIntoTime(TrainingPlan plan, PlanWorkout workout, int minutes, IReadOnlyList<WorkoutRecord> records)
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

        int Minutes() => estimator.MinutesOf(workouts.FromPlan(plan, workout), records);
    }
}
