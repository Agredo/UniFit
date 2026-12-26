using UniFit.Services.Exercises;
using UniFit.Services.Profile;
using UniFit.Services.Statistics;
using UniFit.Services.Time;
using UniFit.Services.Training;

namespace UniFit.Services.Gamification;

public sealed class GamificationService(
    IWorkoutLogService log,
    IProfileService profiles,
    IExerciseService exercises,
    TimeProvider time) : IGamificationService
{
    public async Task<PlayerStatus> GetStatusAsync()
    {
        var records = (await log.GetAllAsync()).OrderBy(record => record.FinishedAtUnixSeconds).ToList();
        var target = (await profiles.GetAsync()).WeeklyTarget;
        var today = time.Today().DayNumber;
        var streaks = WeekCalendar.StreaksOf(records, today);
        var context = new AchievementContext(records, streaks.Best, exercises);
        var points = PointRules.PointsOf(records);
        var level = PointRules.LevelOf(points);
        return new PlayerStatus(
            points,
            level,
            PointRules.PointsForLevel(level),
            PointRules.PointsForLevel(level + 1),
            WeekCalendar.TrainingDaysInWeekOf(records, today),
            target,
            streaks.Current,
            Achievements.All.Select(achievement => StateOf(achievement, context)).ToList());
    }

    public WorkoutReward Compare(PlayerStatus before, PlayerStatus after, IReadOnlyList<PersonalBest> newBests)
    {
        var tiers = before.Achievements.ToDictionary(state => state.Id, state => state.Tier);
        return new WorkoutReward(
            after.Points - before.Points,
            after.Level > before.Level ? after.Level : null,
            after.Achievements.Where(state => state.Tier > tiers.GetValueOrDefault(state.Id)).ToList(),
            newBests,
            before.DaysThisWeek < before.WeeklyTarget && after.DaysThisWeek >= after.WeeklyTarget);
    }

    private static AchievementState StateOf(Achievement achievement, AchievementContext context)
    {
        var value = achievement.Measure(context);
        return new AchievementState(achievement.Id, achievement.Tiers.Count(tier => value >= tier), achievement.Tiers, value);
    }
}
