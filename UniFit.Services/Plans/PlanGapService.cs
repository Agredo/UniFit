using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Statistics;

namespace UniFit.Services.Plans;

/// <summary>Muscles of one region that a plan leaves out.</summary>
/// <param name="IsWholeRegion">No exercise is made for the region. Otherwise only some of its muscles are missing.</param>
public sealed record PlanGap(BodyRegion Region, IReadOnlyList<Muscle> Muscles, bool IsWholeRegion);

/// <param name="Muscles">What it adds to the plan.</param>
public sealed record GapExercise(string ExerciseId, IReadOnlyList<Muscle> Muscles);

/// <param name="Gaps">Everything that is missing, large regions first.</param>
/// <param name="Exercises">Together they close the gaps.</param>
/// <param name="Unreachable">Muscles without an exercise, because the equipment for it is missing.</param>
/// <param name="ShouldBeBalanced">True for strength training. A plan for yoga or cardio does not have to train everything.</param>
public sealed record PlanGaps(IReadOnlyList<PlanGap> Gaps, IReadOnlyList<GapExercise> Exercises, IReadOnlyList<Muscle> Unreachable, bool ShouldBeBalanced)
{
    public IReadOnlyList<Muscle> Muscles => Gaps.SelectMany(gap => gap.Muscles).ToList();
}

/// <summary>Finds what a plan does not train and exercises for it.</summary>
public interface IPlanGapService
{
    Task<PlanGaps> FindAsync(IReadOnlyList<PlanWorkout> workouts);

    /// <returns>Index of the workout where the exercise fits best.</returns>
    int WorkoutFor(string exerciseId, IReadOnlyList<PlanWorkout> workouts);
}

public sealed class PlanGapService(IExerciseService exercises, IEquipmentService equipment, IPlanSuggestionService suggestions) : IPlanGapService
{
    private const int StrengthExercisesForAdvice = 3;
    private const int MinimumLevel = 2;
    private const int HighestLevel = 3;

    private static readonly BodyRegion[] Order =
        [BodyRegion.Back, BodyRegion.Chest, BodyRegion.Legs, BodyRegion.Core, BodyRegion.Hips, BodyRegion.Shoulders, BodyRegion.Arms];

    /// <summary>These need an exercise of their own. The others also get enough while they help.</summary>
    private static readonly BodyRegion[] Large = [BodyRegion.Back, BodyRegion.Chest, BodyRegion.Legs, BodyRegion.Core];

    public async Task<PlanGaps> FindAsync(IReadOnlyList<PlanWorkout> workouts)
    {
        var used = workouts.SelectMany(workout => workout.Items).Select(item => exercises.Get(item.ExerciseId)).Distinct().ToList();
        var trained = new Trained(used);
        var gaps = Order.Select(region => GapOf(region, trained)).OfType<PlanGap>().OrderByDescending(gap => gap.IsWholeRegion).ToList();

        var level = used.Select(exercise => exercise.Level).Append(MinimumLevel).Max();
        var ids = used.Select(exercise => exercise.Id).ToHashSet();
        var inventory = await equipment.GetInventoryAsync();
        var (chosen, unreachable) = (new List<GapExercise>(), new List<Muscle>());
        foreach (var gap in gaps)
        {
            // An exercise for one gap often closes the next one as well.
            for (var wanted = trained.MissingOf(gap); wanted.Count > 0; wanted = wanted.Where(muscle => !trained.Any.Contains(muscle)).ToList())
            {
                if ((suggestions.ExerciseFor(wanted, level, inventory, ids) ?? suggestions.ExerciseFor(wanted, HighestLevel, inventory, ids)) is not { } id)
                {
                    unreachable.AddRange(wanted);
                    break;
                }

                var exercise = exercises.Get(id);
                chosen.Add(new GapExercise(id, gaps.SelectMany(missing => trained.MissingOf(missing)).Where(muscle => exercise.PrimaryMuscles.Contains(muscle) || exercise.SecondaryMuscles.Contains(muscle)).ToList()));
                ids.Add(id);
                trained.Add(exercise);
            }
        }

        return new PlanGaps(gaps, chosen, unreachable, used.Count(exercise => ExerciseEffort.IsStrength(exercise.Category)) >= StrengthExercisesForAdvice);
    }

    public int WorkoutFor(string exerciseId, IReadOnlyList<PlanWorkout> workouts)
    {
        // Calves go to the legs, not to the upper body. Without such a match the shortest workout gets it.
        var category = exercises.Get(exerciseId).Category;
        return Enumerable.Range(0, workouts.Count)
            .OrderByDescending(index => workouts[index].Items.Count(item => exercises.Get(item.ExerciseId).Category == category))
            .ThenBy(index => workouts[index].Items.Count)
            .First();
    }

    private static PlanGap? GapOf(BodyRegion region, Trained trained)
    {
        var muscles = region.Muscles();
        var isWhole = !muscles.Any((Large.Contains(region) ? trained.Mainly : trained.Any).Contains);
        var missing = isWhole ? muscles : muscles.Where(muscle => !trained.Any.Contains(muscle)).ToList();
        return missing.Count == 0 ? null : new PlanGap(region, missing, isWhole);
    }

    private sealed class Trained
    {
        public Trained(IEnumerable<Exercise> exercises)
        {
            foreach (var exercise in exercises)
            {
                Add(exercise);
            }
        }

        public HashSet<Muscle> Mainly { get; } = [];

        /// <summary>Also muscles that only help.</summary>
        public HashSet<Muscle> Any { get; } = [];

        public void Add(Exercise exercise)
        {
            Mainly.UnionWith(exercise.PrimaryMuscles);
            Any.UnionWith(exercise.PrimaryMuscles);
            Any.UnionWith(exercise.SecondaryMuscles);
        }

        public IReadOnlyList<Muscle> MissingOf(PlanGap gap) =>
            gap.IsWholeRegion && !gap.Muscles.Any((Large.Contains(gap.Region) ? Mainly : Any).Contains)
                ? gap.Muscles
                : gap.Muscles.Where(muscle => !Any.Contains(muscle)).ToList();
    }
}
