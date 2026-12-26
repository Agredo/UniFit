using AgredoApplication.SportScience.Energy;
using AgredoApplication.SportScience.Guidelines;
using AgredoApplication.SportScience.Load;
using AgredoApplication.SportScience.Trends;
using AgredoApplication.SportScience.Volume;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Profile;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Statistics;

public sealed class StatisticsService(
    IWorkoutLogService log,
    IExerciseService exercises,
    IProfileService profiles,
    TimeProvider time) : IStatisticsService
{
    private const int DaysPerWeek = 7;

    public async Task<TrainingInsights> GetInsightsAsync(int weeks)
    {
        var records = await log.GetAllAsync();
        var today = time.Today();
        var lastDays = records.Where(record => record.Day > today.DayNumber - DaysPerWeek && record.Day <= today.DayNumber).ToList();
        var weight = (await profiles.GetBodyAsync()).WeightKg;
        var otherMinutes = (await profiles.GetAsync()).OtherEnduranceMinutes ?? 0;

        return new TrainingInsights(
            MusclesOf(lastDays),
            LoadPerWeek(records, today, weeks),
            GuidelineOf(lastDays, otherMinutes),
            weight is { } kilograms ? lastDays.Sum(record => EnergyOf(record, kilograms)) : null,
            lastDays.SelectMany(record => record.Sets).Sum(set => ExerciseEffort.VolumeOf(set, exercises.Get(set.ExerciseId))),
            BestsOf(records));
    }

    public async Task<GoalHistory> GetGoalHistoryAsync(Guid goalId, string exerciseId)
    {
        var days = (await log.GetAllAsync())
            .Where(record => record.GoalId == goalId)
            .SelectMany(record => record.Sets.Where(set => set.ExerciseId == exerciseId).Select(set => (record.Day, Set: set)))
            .GroupBy(entry => entry.Day)
            .OrderBy(day => day.Key)
            .ToList();

        // Only open-ended sets show the real maximum. Planned sets stop earlier and would distort the trend.
        var tests = days
            .Select(day => (Day: day.Key, Best: day.Where(entry => entry.Set.Prescribed == 0).Select(entry => entry.Set.Done).DefaultIfEmpty().Max()))
            .Select(test => new PerformancePoint(test.Day, test.Best));

        return new GoalHistory(days.Select(day => day.Max(entry => entry.Set.Done)).ToList(), PerformanceTrend.Fit(tests));
    }

    public IReadOnlyList<PersonalBest> FindNewBests(IReadOnlyList<WorkoutRecord> earlier, WorkoutRecord workout)
    {
        var before = BestsOf(earlier).ToDictionary(best => best.ExerciseId);
        return BestsOf([workout]).Where(best => before.TryGetValue(best.ExerciseId, out var old) && (best.Kilograms ?? 0, best.Amount).CompareTo((old.Kilograms ?? 0, old.Amount)) > 0).ToList();
    }

    private List<MuscleVolume> MusclesOf(IEnumerable<WorkoutRecord> records)
    {
        var sets = Enum.GetValues<Muscle>().ToDictionary(muscle => muscle, _ => 0d);
        foreach (var set in records.SelectMany(record => record.Sets).Where(set => set.Done > 0))
        {
            var exercise = exercises.Get(set.ExerciseId);
            if (!ExerciseEffort.IsStrength(exercise.Category))
            {
                continue;
            }

            foreach (var muscle in exercise.PrimaryMuscles)
            {
                // Each side is logged on its own, both together are one set.
                sets[muscle] += exercise.PerSide ? .5 : 1;
            }
        }

        return sets.Select(entry => new MuscleVolume(entry.Key, entry.Value, WeeklyVolume.BandOf(entry.Value)))
            .OrderByDescending(volume => volume.Sets)
            .ToList();
    }

    private static int[] LoadPerWeek(IEnumerable<WorkoutRecord> records, DateOnly today, int weeks)
    {
        var firstMonday = today.MondayNumber() - ((weeks - 1) * DaysPerWeek);
        var load = new double[weeks];
        foreach (var record in records.Where(record => record.Effort is not null && record.Day >= firstMonday && record.Day <= today.DayNumber))
        {
            load[(record.Day - firstMonday) / DaysPerWeek] += SessionLoad.Of(ExerciseEffort.ExertionOf(record.Effort!.Value), DurationOf(record));
        }

        return load.Select(value => (int)Math.Round(value)).ToArray();
    }

    private GuidelineProgress GuidelineOf(IReadOnlyList<WorkoutRecord> records, int otherMinutes)
    {
        var vigorous = records.Sum(record => DurationOf(record).TotalMinutes * ShareOf(record, set => ExerciseEffort.MetOf(set) >= WhoGuideline.VigorousFromMet));
        var strengthDays = records
            .Where(record => record.Sets.Any(set => set.Done > 0 && ExerciseEffort.IsStrength(exercises.Get(set.ExerciseId).Category)))
            .Select(record => record.Day)
            .Distinct()
            .Count();
        return WhoGuideline.Assess(new ActivityWeek(otherMinutes, vigorous, strengthDays));
    }

    private double EnergyOf(WorkoutRecord record, double weightKg) =>
        record.Sets.Count == 0
            ? 0
            : ActivityEnergy.Kilocalories(record.Sets.Average(set => ExerciseEffort.MetOf(exercises.Get(set.ExerciseId))), weightKg, DurationOf(record));

    private double ShareOf(WorkoutRecord record, Func<Exercise, bool> matches) =>
        record.Sets.Count == 0 ? 0 : record.Sets.Count(set => matches(exercises.Get(set.ExerciseId))) / (double)record.Sets.Count;

    private static List<PersonalBest> BestsOf(IEnumerable<WorkoutRecord> records) =>
        records.SelectMany(record => record.Sets.Select(set => (record.Day, Set: set)))
            .Where(entry => entry.Set.Done > 0)
            .GroupBy(entry => entry.Set.ExerciseId)
            .Select(group => group.OrderByDescending(entry => entry.Set.Kilograms ?? 0).ThenByDescending(entry => entry.Set.Done).ThenBy(entry => entry.Day).First())
            .Select(best => new PersonalBest(best.Set.ExerciseId, best.Set.Unit, best.Set.Done, DateOnly.FromDayNumber(best.Day), best.Set.Kilograms))
            .OrderByDescending(best => best.Day)
            .ToList();

    private static TimeSpan DurationOf(WorkoutRecord record) => TimeSpan.FromSeconds(record.DurationSeconds);
}
