using AgredoApplication.SportScience.Estimation;
using AgredoApplication.SportScience.Profiles;
using AgredoApplication.SportScience.Volume;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Profile;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Gamification;
using UniFit.Services.Localization;
using UniFit.Services.Presentation;
using UniFit.Services.Profile;
using UniFit.Services.Statistics;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class InsightTests
{
    // 5 January 2026 is a Monday.
    private readonly FakeTime time = new();
    private readonly MemoryRepository repository = new();
    private readonly LocalizationService localization = new(new FakeSettings());
    private readonly WorkoutLogService log;
    private readonly ProfileService profiles;
    private readonly StatisticsService statistics;
    private readonly GamificationService gamification;

    public InsightTests()
    {
        var exercises = new ExerciseService(new ContentCatalog(), localization);
        log = new WorkoutLogService(repository, time);
        profiles = new ProfileService(repository, time);
        statistics = new StatisticsService(log, exercises, profiles, time);
        gamification = new GamificationService(log, profiles, exercises, time);
    }

    private int Today => DateOnly.FromDateTime(time.Now.Date).DayNumber;

    [Fact]
    public async Task Sets_count_for_the_main_muscle_and_two_sides_are_one_set()
    {
        await Add(Today, Effort.Right, 600, ("pushup", 10), ("pushup", 9), ("donkey-kick", 12), ("donkey-kick", 12));
        var muscles = (await statistics.GetInsightsAsync(4)).Muscles.ToDictionary(volume => volume.Muscle);
        Assert.Equal((2, VolumeBand.Low), (muscles[Muscle.Chest].Sets, muscles[Muscle.Chest].Band));
        Assert.Equal(1, muscles[Muscle.Glutes].Sets);
        Assert.Equal(VolumeBand.None, muscles[Muscle.Calves].Band);
    }

    [Fact]
    public async Task Energy_needs_a_weight_and_load_needs_the_effort()
    {
        await Add(Today, Effort.Hard, 1800, ("squat", 20));
        await Add(Today, null, 1800, ("squat", 20));
        Assert.Null((await statistics.GetInsightsAsync(2)).EnergyKcal);

        await profiles.SaveAsync(new UserProfile(), 80);
        var insights = await statistics.GetInsightsAsync(2);
        Assert.Equal(2 * 3.8 * 3.5 * 80 / 200 * 30, insights.EnergyKcal!.Value, 3);
        Assert.Equal(new[] { 0, 240 }, insights.LoadPerWeek);
    }

    [Fact]
    public async Task Points_have_a_daily_maximum()
    {
        await Add(Today, Effort.Right, 3600, ("squat", 20));
        await Add(Today, Effort.Right, 3600, ("squat", 20));
        Assert.Equal(PointRules.PerDayMaximum, (await gamification.GetStatusAsync()).Points);
    }

    [Fact]
    public async Task Rest_days_do_not_break_the_week_streak_and_a_new_target_does_not_change_the_past()
    {
        foreach (var week in new[] { 1, 2 })
        {
            foreach (var day in new[] { 0, 2, 4 })
            {
                await Add(Today - (week * 7) + day, Effort.Right, 600, ("squat", 20));
            }
        }

        await profiles.SaveAsync(new UserProfile { WeeklyTarget = 6 }, null);
        var status = await gamification.GetStatusAsync();
        Assert.Equal((2, 0, 6), (status.WeekStreak, status.DaysThisWeek, status.WeeklyTarget));
        Assert.Equal(1, status.Achievements.Single(state => state.Id == "Weeks").Tier);
    }

    [Fact]
    public async Task A_workout_reports_new_badges_and_real_records_only()
    {
        var before = await gamification.GetStatusAsync();
        var first = await Add(Today - 1, Effort.Right, 600, ("squat", 20));
        Assert.Empty(statistics.FindNewBests([], first));
        var reward = gamification.Compare(before, await gamification.GetStatusAsync(), []);
        Assert.Equal("Workouts", Assert.Single(reward.Achievements).Id);

        var second = await Add(Today, Effort.Right, 600, ("squat", 25), ("pushup", 5));
        Assert.Equal(("squat", 25), (Assert.Single(statistics.FindNewBests([first], second)).ExerciseId, statistics.FindNewBests([first], second)[0].Amount));
    }

    [Fact]
    public async Task A_deleted_workout_leaves_no_points_badges_or_records()
    {
        await Add(Today - 1, Effort.Right, 600, ("squat", 20));
        var wrong = await Add(Today, Effort.Right, 600, ("squat", 500));
        await log.DeleteAsync(wrong.Id);

        var status = await gamification.GetStatusAsync();
        Assert.Equal(20, status.Points);
        Assert.Equal(0, status.Achievements.Single(state => state.Id == "Reps").Tier);
        Assert.Equal(20, Assert.Single((await statistics.GetInsightsAsync(1)).Bests).Amount);
    }

    [Fact]
    public async Task Only_maximum_tests_feed_the_trend_of_a_goal()
    {
        var goal = Guid.NewGuid();
        for (var week = 0; week < 5; week++)
        {
            await log.AddAsync(new WorkoutRecord { Day = Today + (week * 7), GoalId = goal, Sets = [new SetRecord { ExerciseId = "pushup", Prescribed = 0, Done = 10 + (week * 2) }] });
            await log.AddAsync(new WorkoutRecord { Day = Today + (week * 7) + 2, GoalId = goal, Sets = [new SetRecord { ExerciseId = "pushup", Prescribed = 5, Done = 5 }] });
        }

        var history = await statistics.GetGoalHistoryAsync(new Goal { Id = goal, ExerciseId = "pushup" });
        Assert.Equal(10, history.Bests.Count);
        Assert.True(history.Trend!.IsReliablyRising);
    }

    [Fact]
    public async Task The_profile_keeps_what_was_entered_and_rejects_impossible_numbers()
    {
        var presenter = new ProfilePresenter(profiles, EstimationEngine.CreateDefault(), localization, time);
        var input = new ProfileInput("1986", nameof(Sex.Female), "170", "65,5", "", "", null, "", 4);
        Assert.Null(await presenter.SaveAsync(input));
        Assert.Equal(65.5, (await profiles.GetBodyAsync()).WeightKg);
        Assert.Equal("65.5", (await presenter.GetAsync()).Input.Weight);
        Assert.Contains("1,360", (await presenter.GetAsync()).Metrics[0].Value);

        Assert.Contains("Height", await presenter.SaveAsync(input with { Height = "17" }));
        Assert.Equal(170, (await profiles.GetBodyAsync()).HeightCm);

        await profiles.DeleteAsync();
        Assert.Null((await profiles.GetBodyAsync()).WeightKg);
    }

    [Fact]
    public async Task Every_badge_metric_and_option_has_a_text_in_both_languages()
    {
        var presenter = new ProfilePresenter(profiles, EstimationEngine.CreateDefault(), localization, time);
        foreach (var language in localization.SupportedLanguages)
        {
            localization.SetLanguage(language);
            var texts = (await gamification.GetStatusAsync()).Achievements.SelectMany(state => new[] { localization[$"Badge_{state.Id}"], localization[$"BadgeText_{state.Id}"] })
                .Concat(presenter.SexOptions().Concat(presenter.ActivityOptions()).Select(option => option.Name))
                .Concat(EstimationEngine.DefaultEstimators.Select(estimator => localization[$"Method_{estimator.MethodId.Replace('-', '_')}"]))
                .Concat(Enum.GetValues<ProfileField>().Select(field => localization[$"Field_{field}"]))
                .Concat(Enum.GetValues<VolumeBand>().Select(band => localization[$"Band_{band}"]));
            Assert.All(texts, text => Assert.False(string.IsNullOrEmpty(text) || text.Contains('_'), text));
        }
    }

    private async Task<WorkoutRecord> Add(int day, Effort? effort, int seconds, params (string Exercise, int Done)[] sets)
    {
        var record = new WorkoutRecord
        {
            Day = day,
            FinishedAtUnixSeconds = day * 86400L,
            DurationSeconds = seconds,
            Effort = effort,
            Sets = sets.Select(set => new SetRecord { ExerciseId = set.Exercise, Unit = MeasureUnit.Reps, Prescribed = set.Done, Done = set.Done }).ToList(),
        };
        await log.AddAsync(record);
        return record;
    }
}
