using UniFit.Models.Exercises;
using UniFit.Models.Training;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class WorkoutRunnerTests
{
    private readonly FakeTime time = new();
    private readonly FakeTicker ticker = new();
    private readonly WorkoutRunner runner;

    public WorkoutRunnerTests() => runner = new WorkoutRunner(ticker, time, new SilentCues());

    [Fact]
    public void Leads_from_set_to_break_to_timed_set_to_the_end()
    {
        runner.Start(new Workout("Test", [
            new WorkoutStep("pushup", MeasureUnit.Reps, 10, 60, 1, 1),
            new WorkoutStep("plank", MeasureUnit.Seconds, 30, 0, 1, 1)]));

        runner.CompleteSet(9);
        Assert.Equal(WorkoutPhase.Resting, runner.Phase);

        Pass(60);
        Assert.Equal(WorkoutPhase.Timing, runner.Phase);

        Pass(30);
        Assert.Equal(WorkoutPhase.Finished, runner.Phase);
        Assert.Equal(new[] { 9, 30 }, runner.Results);
        Assert.Equal(90, runner.ElapsedSeconds);
    }

    [Fact]
    public void A_break_can_be_extended_and_skipped()
    {
        runner.Start(new Workout("Test", [
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 30, 1, 2),
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 0, 2, 2)]));
        runner.CompleteSet(10);
        runner.ExtendRest(15);
        Assert.Equal(45, runner.Seconds);

        runner.SkipRest();
        Assert.Equal(WorkoutPhase.Ready, runner.Phase);
        Assert.Equal(1, runner.StepIndex);
    }

    [Fact]
    public void Stopping_a_timed_set_early_counts_the_seconds_held()
    {
        runner.Start(new Workout("Test", [new WorkoutStep("plank", MeasureUnit.Seconds, 60, 0, 1, 1)]));
        runner.StartTimer();
        Pass(25);
        runner.StopTimer();
        Assert.Equal(new[] { 25 }, runner.Results);
    }

    [Fact]
    public void A_pause_stops_the_break_and_does_not_count_as_training()
    {
        runner.Start(new Workout("Test", [
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 30, 1, 2),
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 0, 2, 2)]));
        runner.CompleteSet(10);
        Pass(10);
        runner.Pause();
        Pass(600);
        Assert.Equal((WorkoutPhase.Resting, 20), (runner.Phase, runner.Seconds));

        runner.Resume();
        Pass(20);
        runner.CompleteSet(10);
        Assert.Equal((WorkoutPhase.Finished, 30), (runner.Phase, runner.ElapsedSeconds));
    }

    [Fact]
    public void A_workout_can_end_early_with_the_sets_done_so_far()
    {
        runner.Start(new Workout("Test", [
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 30, 1, 2),
            new WorkoutStep("squat", MeasureUnit.Reps, 10, 0, 2, 2)]));
        runner.FinishEarly();
        Assert.Equal(WorkoutPhase.Ready, runner.Phase);

        runner.CompleteSet(8);
        runner.FinishEarly();
        Assert.Equal(WorkoutPhase.Finished, runner.Phase);
        Assert.Equal(new[] { 8 }, runner.Results);
    }

    private void Pass(int seconds)
    {
        time.Now = time.Now.AddSeconds(seconds);
        ticker.Raise();
    }
}
