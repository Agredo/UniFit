using UniFit.Data.Content;
using UniFit.Models.Goals;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Localization;
using Xunit;

namespace UniFit.Tests;

public class ProgressionTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);
    private readonly ProgressionService progression;

    public ProgressionTests()
    {
        progression = new ProgressionService(new ExerciseService(new ContentCatalog(), new LocalizationService(new FakeSettings())));
    }

    [Theory]
    [InlineData(GoalPace.Reliable)]
    [InlineData(GoalPace.Fast)]
    public void Following_the_plan_reaches_fifty_situps(GoalPace pace)
    {
        var goal = progression.Create("situp", 50, 15, pace, GoalStyle.SingleSet, Monday);
        var days = Simulate(goal, maxDays: 365);

        Assert.NotNull(goal.ReachedDay);
        Assert.InRange(days, 14, 200);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(8)]
    public void Small_numbers_do_not_get_stuck(int start)
    {
        var goal = progression.Create("pushup", 20, start, GoalPace.Reliable, GoalStyle.SingleSet, Monday);
        Assert.InRange(Simulate(goal, maxDays: 365), 14, 300);
    }

    [Fact]
    public void Fast_gets_there_before_reliable()
    {
        var reliable = Simulate(progression.Create("squat", 50, 20, GoalPace.Reliable, GoalStyle.SingleSet, Monday), 365);
        var fast = Simulate(progression.Create("squat", 50, 20, GoalPace.Fast, GoalStyle.SingleSet, Monday), 365);

        Assert.True(fast < reliable);
    }

    [Fact]
    public void Build_days_are_never_back_to_back()
    {
        var goal = progression.Create("pushup", 20, 8, GoalPace.Fast, GoalStyle.SingleSet, Monday);
        Assert.Equal(DayKind.Build, Train(goal, Monday));
        Assert.Equal(DayKind.Light, Train(goal, Monday.AddDays(1)));
        Assert.Equal(DayKind.Build, Train(goal, Monday.AddDays(2)));
    }

    [Fact]
    public void Beginners_start_with_an_easier_variation_and_return_to_the_target()
    {
        var goal = progression.Create("pushup", 20, 2, GoalPace.Reliable, GoalStyle.SingleSet, Monday);
        Assert.Equal("knee-pushup", goal.TrainingExerciseId);
        Assert.Equal(DayKind.Test, progression.Prescribe(goal, Monday, 0)!.Kind);

        progression.Apply(goal, new SessionOutcome(DayKind.Test, "knee-pushup", 1, [16], Effort.Right, Monday));

        Assert.Equal("pushup", goal.TrainingExerciseId);
        Assert.Null(progression.Prescribe(goal, Monday, 0));
        Assert.Equal(DayKind.Test, progression.Prescribe(goal, Monday.AddDays(1), 0)!.Kind);
    }

    [Fact]
    public void A_split_goal_stops_at_the_daily_total()
    {
        var goal = progression.Create("situp", 50, 20, GoalPace.Reliable, GoalStyle.Distributed, Monday);
        Assert.Equal(10, progression.Prescribe(goal, Monday, 0)!.Amount);
        Assert.Equal(5, progression.Prescribe(goal, Monday, 45)!.Amount);
        Assert.Null(progression.Prescribe(goal, Monday, 50));
    }

    [Fact]
    public void A_missed_session_lowers_the_load()
    {
        var goal = progression.Create("situp", 50, 20, GoalPace.Reliable, GoalStyle.SingleSet, Monday);
        progression.Apply(goal, new SessionOutcome(DayKind.Build, "situp", 12, [12, 8, 5, 3], Effort.Hard, Monday));
        Assert.True(goal.EstimatedMax < 20);
    }

    private DayKind Train(Goal goal, DateOnly day)
    {
        var work = progression.Prescribe(goal, day, 0)!;
        progression.Apply(goal, new SessionOutcome(work.Kind, work.ExerciseId, work.Amount, Enumerable.Repeat(work.Amount, work.Sets).ToList(), Effort.Right, day));
        return work.Kind;
    }

    /// <summary>Someone who trains daily, finds the sets right and tests exactly at the estimate.</summary>
    private int Simulate(Goal goal, int maxDays)
    {
        for (var day = 0; day < maxDays; day++)
        {
            if (goal.ReachedDay is not null)
            {
                return day;
            }

            Train(goal, Monday.AddDays(day));
        }

        return maxDays;
    }
}
