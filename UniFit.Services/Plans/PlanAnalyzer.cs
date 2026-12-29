using AgredoApplication.SportScience.Energy;
using AgredoApplication.SportScience.Guidelines;
using AgredoApplication.SportScience.Volume;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Exercises;
using UniFit.Services.Profile;
using UniFit.Services.Statistics;
using UniFit.Services.Training;

namespace UniFit.Services.Plans;

public sealed class PlanAnalyzer(IExerciseService exercises, IWorkoutFactory workouts, IPlanService plans, IProfileService profiles) : IPlanAnalyzer
{
    private const int DaysPerWeek = 7;

    /// <summary>Ten years. A shared file can contain any number.</summary>
    private const int MaximumWeeks = 520;

    public async Task<PlanAnalysis> AnalyzeAsync(TrainingPlan plan, int completedWorkouts = 0)
    {
        var weeks = Math.Clamp(plan.Weeks, 1, MaximumWeeks);
        var perWeek = Math.Clamp(plan.DaysPerWeek, 1, DaysPerWeek);
        var total = weeks * perWeek;
        var first = SecondsOf(plan, 0);
        var last = SecondsOf(plan, weeks - 1);

        // The workouts take turns, no matter where a week ends.
        var totalSeconds = Enumerable.Range(0, weeks)
            .Select(week => (Week: week, Seconds: SecondsOf(plan, week)))
            .Sum(entry => Enumerable.Range(entry.Week * perWeek, perWeek).Sum(number => entry.Seconds[number % entry.Seconds.Count]));

        var left = Math.Max(0, total - completedWorkouts);
        var turns = perWeek / (double)plan.Workouts.Count;
        var items = plan.Workouts.SelectMany(workout => workout.Items.Select(item => (Exercise: exercises.Get(item.ExerciseId), Sets: workout.Rounds * turns))).ToList();
        var used = items.Select(item => item.Exercise).Distinct().ToList();
        var sets = SetsOf(items);
        var primary = used.SelectMany(exercise => exercise.PrimaryMuscles).Distinct().OrderByDescending(muscle => sets.GetValueOrDefault(muscle)).ThenBy(muscle => muscle).ToList();
        var strengthWorkouts = plan.Workouts.Count(workout => workout.Items.Any(item => ExerciseEffort.IsStrength(exercises.Get(item.ExerciseId).Category)));
        var weight = (await profiles.GetBodyAsync()).WeightKg;

        return new PlanAnalysis(
            total,
            first.Min(),
            first.Max(),
            first.Average(),
            last.Average(),
            totalSeconds,
            (int)Math.Ceiling(left * DaysPerWeek / (double)perWeek),
            used.Count,
            items.Sum(item => item.Sets),
            primary,
            used.SelectMany(exercise => exercise.SecondaryMuscles).Distinct().Except(primary).Order().ToList(),
            sets.Select(entry => new MuscleVolume(entry.Key, entry.Value, WeeklyVolume.BandOf(entry.Value))).OrderByDescending(volume => volume.Sets).ThenBy(volume => volume.Muscle).ToList(),
            new EffectRating
            {
                Strength = Average(items, rating => rating.Strength),
                Cardio = Average(items, rating => rating.Cardio),
                Mobility = Average(items, rating => rating.Mobility),
            },
            strengthWorkouts * turns,
            EnduranceOf(plan, first, turns),
            weight is { } kilograms ? plan.Workouts.Select((workout, index) => EnergyOf(workout, first[index], kilograms)).Average() : null);
    }

    private List<double> SecondsOf(TrainingPlan plan, int week) =>
        plan.Workouts.Select(workout => plans.EstimateSeconds(workouts.FromPlan(plan, workout, week))).ToList();

    private static Dictionary<Muscle, double> SetsOf(IEnumerable<(Exercise Exercise, double Sets)> items) => items
        .Where(item => ExerciseEffort.IsStrength(item.Exercise.Category))
        .SelectMany(item => item.Exercise.PrimaryMuscles.Select(muscle => (Muscle: muscle, item.Sets)))
        .GroupBy(entry => entry.Muscle)
        .ToDictionary(group => group.Key, group => group.Sum(entry => entry.Sets));

    // An exercise that comes more often counts more.
    private static int Average(IReadOnlyList<(Exercise Exercise, double Sets)> items, Func<EffectRating, int> value)
    {
        var sets = items.Sum(item => item.Sets);
        return sets > 0 ? (int)Math.Round(items.Sum(item => value(item.Exercise.Rating) * item.Sets) / sets, MidpointRounding.AwayFromZero) : 0;
    }

    private double EnduranceOf(TrainingPlan plan, List<double> seconds, double turns)
    {
        var minutes = plan.Workouts.Select((workout, index) =>
            seconds[index] / 60 * workout.Items.Count(item => ExerciseEffort.MetOf(exercises.Get(item.ExerciseId)) >= WhoGuideline.VigorousFromMet) / Math.Max(1, workout.Items.Count));
        return WhoGuideline.Assess(new ActivityWeek(0, minutes.Sum() * turns, 0)).EquivalentMinutes;
    }

    private double EnergyOf(PlanWorkout workout, double seconds, double weightKg) =>
        workout.Items.Count == 0
            ? 0
            : ActivityEnergy.Kilocalories(workout.Items.Average(item => ExerciseEffort.MetOf(exercises.Get(item.ExerciseId))), weightKg, TimeSpan.FromSeconds(seconds));
}
