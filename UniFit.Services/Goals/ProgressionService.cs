using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Exercises;

namespace UniFit.Services.Goals;

/// <summary>
/// Plans the way to a daily target.
/// <para>
/// Backed by the sources in <c>sources.json</c>: sets stop short of failure, and regular training
/// counts more than a complicated scheme. The concrete numbers below (percentages, growth rates,
/// test interval) are careful rules of thumb, not values taken from a study. They are kept together
/// here so that they can be tuned in one place.
/// </para>
/// </summary>
public sealed class ProgressionService(IExerciseService exercises) : IProgressionService
{
    private sealed record PaceRules(
        int BuildSets,
        double BuildShare,
        int RestSeconds,
        int LightSets,
        double LightShare,
        int SessionsPerTest,
        double GrowthFactor,
        double SlowWeeklyGrowth,
        double FastWeeklyGrowth);

    private static readonly PaceRules Reliable = new(4, .60, 90, 1, .40, 6, 1.0, .04, .08);
    private static readonly PaceRules Fast = new(5, .70, 75, 2, .50, 4, 1.5, .06, .12);

    private const double SpreadShare = .50;
    private const int SpreadSetsPerDay = 6;

    public Goal Create(string exerciseId, int target, int currentMax, GoalPace pace, GoalStyle style, DateOnly today)
    {
        var exercise = exercises.Get(exerciseId);
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(currentMax);

        var goal = new Goal
        {
            ExerciseId = exerciseId,
            TrainingExerciseId = exerciseId,
            Target = target,
            Pace = pace,
            Style = style,
            CreatedDay = today.DayNumber,
            StartMax = currentMax,
            EstimatedMax = currentMax,
            BestSet = currentMax,
            StepUpAt = StepUpThreshold(exercise.Measure),
        };

        if (currentMax >= target)
        {
            goal.ReachedDay = today.DayNumber;
        }
        else if (currentMax < MinimumForTraining(exercise.Measure))
        {
            StepDown(goal, exercise);
        }

        return goal;
    }

    public Goal CreateUnmeasured(string exerciseId, int target, GoalPace pace, DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(target, 1);
        var unit = exercises.Get(exerciseId).Measure;
        return new Goal
        {
            ExerciseId = exerciseId,
            TrainingExerciseId = exerciseId,
            Target = target,
            Pace = pace,
            Style = GoalStyle.SingleSet,
            CreatedDay = today.DayNumber,
            EstimatedMax = MinimumForTraining(unit),
            StepUpAt = StepUpThreshold(unit),
            TestDue = true,
        };
    }

    public Prescription Light(Goal goal) => Block(goal, exercises.Get(goal.TrainingExerciseId), DayKind.Light);

    public Prescription? Prescribe(Goal goal, DateOnly today, int doneToday)
    {
        var exercise = exercises.Get(goal.TrainingExerciseId);
        var unit = exercise.Measure;

        if (goal.ReachedDay is not null)
        {
            if (doneToday >= goal.Target)
            {
                return null;
            }

            return goal.Style == GoalStyle.Distributed
                ? Spread(goal, exercise, goal.Target, doneToday)
                : new Prescription(DayKind.Maintain, exercise.Id, unit, 1, goal.Target, 0, goal.Target);
        }

        if (goal.TestDue || goal.EstimatedMax < 1)
        {
            // A test only says something about rested muscles, so it waits for a day off.
            var daysSinceBuild = goal.LastBuildDay is { } buildDay ? today.DayNumber - buildDay : int.MaxValue;
            if (daysSinceBuild <= 0)
            {
                return null;
            }

            if (daysSinceBuild > 1 || goal.EstimatedMax < 1)
            {
                return new Prescription(DayKind.Test, exercise.Id, unit, 1, Math.Max(1, (int)goal.EstimatedMax), 0, 0);
            }

            return doneToday > 0 ? null : Block(goal, exercise, DayKind.Light);
        }

        if (goal.Style == GoalStyle.Distributed)
        {
            var dayTotal = Math.Min(goal.Target, Share(goal, SpreadShare) * SpreadSetsPerDay);
            return doneToday >= dayTotal ? null : Spread(goal, exercise, dayTotal, doneToday);
        }

        if (doneToday > 0)
        {
            return null;
        }

        var restedOneDay = goal.LastBuildDay is not { } last || today.DayNumber - last >= 2;
        return Block(goal, exercise, restedOneDay ? DayKind.Build : DayKind.Light);
    }

    public void Apply(Goal goal, SessionOutcome outcome)
    {
        if (outcome.Sets.Count == 0 || outcome.ExerciseId != goal.TrainingExerciseId)
        {
            return;
        }

        var best = outcome.Sets.Max();
        var trainsTarget = goal.TrainingExerciseId == goal.ExerciseId;
        if (trainsTarget)
        {
            goal.BestSet = Math.Max(goal.BestSet, best);
        }

        if (trainsTarget && best >= goal.Target)
        {
            MarkReached(goal, outcome.Day);
            return;
        }

        switch (outcome.Kind)
        {
            case DayKind.Test:
                ApplyTest(goal, best + outcome.Reserve, outcome.Day);
                break;

            case DayKind.Build:
                Adjust(goal, outcome, RulesOf(goal.Pace).GrowthFactor);
                goal.LastBuildDay = outcome.Day.DayNumber;
                CountTowardsTest(goal);
                break;

            case DayKind.Spread:
                // Several sets make one day, so each of them moves the estimate only a little.
                Adjust(goal, outcome, RulesOf(goal.Pace).GrowthFactor / SpreadSetsPerDay);
                if (goal.LastBuildDay != outcome.Day.DayNumber)
                {
                    goal.LastBuildDay = outcome.Day.DayNumber;
                    CountTowardsTest(goal);
                }

                break;
        }
    }

    public GoalForecast Forecast(Goal goal)
    {
        if (goal.ReachedDay is not null)
        {
            return new GoalForecast(0, 0, true);
        }

        if (goal.IsUnmeasured())
        {
            return new GoalForecast(0, 0, false);
        }

        var rules = RulesOf(goal.Pace);
        var needed = goal.Style == GoalStyle.Distributed ? goal.Target / (SpreadShare * SpreadSetsPerDay) : goal.Target;

        // While an easier variation is trained, the target exercise starts close to zero.
        var current = Math.Max(3, goal.TrainingExerciseId == goal.ExerciseId ? goal.EstimatedMax : goal.BestSet);
        var ratio = Math.Max(1, needed / current);

        var min = WeeksFor(ratio, rules.FastWeeklyGrowth);
        var max = WeeksFor(ratio, rules.SlowWeeklyGrowth);
        return new GoalForecast(min, Math.Max(min, max), false);
    }

    public int SuggestNextTarget(Goal goal) => (int)Math.Ceiling(goal.Target * 1.25 / 5) * 5;

    public void RaiseTarget(Goal goal, int target)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(target, goal.Target);
        goal.EstimatedMax = Math.Max(goal.EstimatedMax, goal.BestSet);
        goal.Target = target;
        goal.ReachedDay = null;
        goal.TestDue = false;
        goal.BuildSessionsSinceTest = 0;
    }

    public void MarkReached(Goal goal, DateOnly day)
    {
        goal.ReachedDay ??= day.DayNumber;
        goal.TestDue = false;
    }

    private static Prescription Block(Goal goal, Exercise exercise, DayKind kind)
    {
        var rules = RulesOf(goal.Pace);
        var (sets, share) = kind == DayKind.Build ? (rules.BuildSets, rules.BuildShare) : (rules.LightSets, rules.LightShare);
        var perSet = Share(goal, share);
        return new Prescription(kind, exercise.Id, exercise.Measure, sets, perSet, rules.RestSeconds, sets * perSet);
    }

    private static Prescription Spread(Goal goal, Exercise exercise, int dayTotal, int doneToday) =>
        new(DayKind.Spread, exercise.Id, exercise.Measure, 1, Math.Min(Share(goal, SpreadShare), dayTotal - doneToday), 0, dayTotal);

    private void ApplyTest(Goal goal, int result, DateOnly day)
    {
        goal.TestDue = false;
        goal.BuildSessionsSinceTest = 0;

        // A test only counts whole repetitions. Confirming the estimate must not cut off its fraction,
        // otherwise someone with a maximum of five would never get to six.
        goal.EstimatedMax = result >= (int)goal.EstimatedMax ? Math.Max(goal.EstimatedMax, result) : result;

        var current = exercises.Get(goal.TrainingExerciseId);
        if (result < MinimumForTraining(current.Measure))
        {
            StepDown(goal, current);
        }
        else if (goal.TrainingExerciseId != goal.ExerciseId && result >= goal.StepUpAt)
        {
            StepUp(goal);
            goal.LastBuildDay = day.DayNumber;
        }
    }

    private void StepDown(Goal goal, Exercise current)
    {
        if (current.Easier is null)
        {
            // No easier variation exists: keep training with single repetitions.
            goal.EstimatedMax = Math.Max(1, goal.EstimatedMax);
            return;
        }

        goal.TrainingExerciseId = current.Easier;
        if (goal.EasierMax > 0)
        {
            // Came from the easier variation before. Build more strength there before the next try.
            goal.EstimatedMax = goal.EasierMax;
            goal.StepUpAt += StepUpThreshold(current.Measure) / 3;
            goal.TestDue = false;
        }
        else
        {
            goal.EstimatedMax = 0;
            goal.TestDue = true;
        }
    }

    private void StepUp(Goal goal)
    {
        // Walk down from the target exercise until the variation right above the current one is found.
        var next = goal.ExerciseId;
        while (exercises.Get(next).Easier is { } easier && easier != goal.TrainingExerciseId)
        {
            next = easier;
        }

        goal.EasierMax = goal.EstimatedMax;
        goal.TrainingExerciseId = next;
        goal.EstimatedMax = 0;
        goal.TestDue = true;
    }

    private static void Adjust(Goal goal, SessionOutcome outcome, double factor)
    {
        var completion = outcome.Sets.Average() / Math.Max(1, outcome.Prescribed);
        var change = completion < .85
            ? -.05
            : outcome.Effort switch
            {
                Effort.Easy => .04 * factor,
                Effort.Right => .02 * factor,
                _ => 0,
            };

        // A set that was clearly longer than planned proves a higher maximum.
        goal.EstimatedMax = Math.Max(goal.EstimatedMax * (1 + change), outcome.Sets.Max());
    }

    private static void CountTowardsTest(Goal goal)
    {
        goal.BuildSessionsSinceTest++;
        goal.TestDue = goal.BuildSessionsSinceTest >= RulesOf(goal.Pace).SessionsPerTest;
    }

    private static int Share(Goal goal, double share) =>
        Math.Clamp((int)Math.Round(goal.EstimatedMax * share, MidpointRounding.AwayFromZero), 1, goal.Target);

    private static int WeeksFor(double ratio, double weeklyGrowth) =>
        Math.Max(1, (int)Math.Ceiling(Math.Log(ratio) / Math.Log(1 + weeklyGrowth)));

    private static PaceRules RulesOf(GoalPace pace) => pace == GoalPace.Fast ? Fast : Reliable;

    private static int MinimumForTraining(MeasureUnit unit) => unit == MeasureUnit.Seconds ? 10 : 5;

    private static int StepUpThreshold(MeasureUnit unit) => unit == MeasureUnit.Seconds ? 45 : 15;
}
