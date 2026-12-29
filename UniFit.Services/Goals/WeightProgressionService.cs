using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;

namespace UniFit.Services.Goals;

/// <summary>
/// Plans the way to a set with a weight, for example ten repetitions with 2 × 15 kg.
/// <para>
/// Training days come every other day. They use the double progression of <see cref="LoadProgression"/>
/// and only weights that are there. The numbers below are careful rules of thumb, not values from a study.
/// </para>
/// </summary>
public sealed class WeightProgressionService(IExerciseService exercises) : IWeightProgressionService
{
    /// <param name="Reserve">Repetitions that are left over in the very first session.</param>
    private sealed record PaceRules(int Sets, int RestSeconds, int Reserve, double SlowWeeklyGrowth, double FastWeeklyGrowth);

    private static readonly PaceRules Reliable = new(3, 120, 3, .01, .025);
    private static readonly PaceRules Fast = new(4, 120, 2, .015, .035);

    private const int DaysBetweenSessions = 2;
    private const int DaysBetweenMaintenance = 3;
    private const int SecondStep = 5;

    /// <summary>Only the target weight itself fills the bar, not many repetitions with a lighter one.</summary>
    private const double AlmostThere = .99;

    public Goal Create(GoalDraft draft, DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(draft.Target, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(draft.CurrentMax);
        if (draft is { IsUnknown: true, TargetKilograms: > 0 })
        {
            return new Goal
            {
                ExerciseId = draft.ExerciseId,
                TrainingExerciseId = draft.ExerciseId,
                Target = draft.Target,
                TargetKilograms = draft.TargetKilograms,
                Pace = draft.Pace,
                Style = GoalStyle.SingleSet,
                CreatedDay = today.DayNumber,
            };
        }

        if (draft is not { TargetKilograms: > 0, CurrentKilograms: > 0 })
        {
            throw new ArgumentException("A goal with a weight needs the target weight and the current one.", nameof(draft));
        }

        var target = draft.TargetKilograms.Value;
        var current = draft.CurrentKilograms.Value;
        return new Goal
        {
            ExerciseId = draft.ExerciseId,
            TrainingExerciseId = draft.ExerciseId,
            Target = draft.Target,
            TargetKilograms = target,
            Pace = draft.Pace,
            Style = GoalStyle.SingleSet,
            CreatedDay = today.DayNumber,
            StartMax = draft.CurrentMax,
            StartKilograms = current,
            BestSet = draft.CurrentMax,
            BestKilograms = current,
            ReachedDay = current >= target && draft.CurrentMax >= draft.Target ? today.DayNumber : null,
        };
    }

    public Prescription? Prescribe(Goal goal, DateOnly today, LastLoad? last, IReadOnlyList<double> available)
    {
        if (last is null && goal.IsUnmeasured())
        {
            return null; // The first workout looks for the weight.
        }

        var isReached = goal.ReachedDay is not null;
        if (last is not null && today.DayNumber - last.Day < (isReached ? DaysBetweenMaintenance : DaysBetweenSessions))
        {
            return null;
        }

        var exercise = exercises.Get(goal.ExerciseId);
        var weights = UsefulWeights(goal, available);
        if (isReached)
        {
            return new Prescription(DayKind.Maintain, exercise.Id, exercise.Measure, 1, goal.Target, 0, goal.Target, weights[^1]);
        }

        var rules = RulesOf(goal.Pace);
        var next = last is null ? Start(goal, exercise.Measure, rules, weights) : Next(goal, exercise.Measure, last, weights);
        return new Prescription(DayKind.Build, exercise.Id, exercise.Measure, rules.Sets, next.Amount, rules.RestSeconds, rules.Sets * next.Amount, next.Kilograms);
    }

    public void Apply(Goal goal, SessionOutcome outcome)
    {
        if (outcome.ExerciseId != goal.ExerciseId)
        {
            return;
        }

        var unit = exercises.Get(goal.ExerciseId).Measure;
        foreach (var set in outcome.Performed)
        {
            if (set is not { Amount: > 0, Kilograms: { } kilograms })
            {
                continue;
            }

            if (LoadStrength.Of(kilograms, set.Amount, unit) > BestStrength(goal, unit))
            {
                goal.BestSet = set.Amount;
                goal.BestKilograms = kilograms;
            }

            if (kilograms >= goal.TargetKilograms && set.Amount >= goal.Target)
            {
                goal.ReachedDay ??= outcome.Day.DayNumber;
            }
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

        var unit = exercises.Get(goal.ExerciseId).Measure;
        var ratio = Math.Max(1, TargetStrength(goal, unit) / BestStrength(goal, unit));
        var rules = RulesOf(goal.Pace);
        return new GoalForecast(WeeksFor(ratio, rules.FastWeeklyGrowth), WeeksFor(ratio, rules.SlowWeeklyGrowth), false);
    }

    public double ProgressOf(Goal goal)
    {
        var unit = exercises.Get(goal.ExerciseId).Measure;
        return goal.ReachedDay is not null ? 1 : Math.Clamp(BestStrength(goal, unit) / TargetStrength(goal, unit), 0, AlmostThere);
    }

    public void RaiseTarget(Goal goal, double kilograms)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(kilograms, goal.TargetKilograms ?? 0);
        goal.TargetKilograms = kilograms;
        goal.ReachedDay = null;
    }

    /// <summary>Nothing heavier than needed. Without any equipment the two weights of the goal have to do.</summary>
    private static List<double> UsefulWeights(Goal goal, IReadOnlyList<double> available)
    {
        var target = goal.TargetKilograms!.Value;
        IReadOnlyList<double> weights = available.Count > 0 ? available : new[] { goal.StartKilograms, target }.Distinct().Order().ToList();
        var enough = weights.FirstOrDefault(weight => weight >= target, weights[^1]);
        return weights.Where(weight => weight <= enough).ToList();
    }

    /// <summary>The first session: a weight that surely works, never above the one that was entered.</summary>
    private static NextLoad Start(Goal goal, MeasureUnit unit, PaceRules rules, List<double> weights) =>
        LoadProgression.Start(goal.StartKilograms, goal.StartMax, goal.Target, rules.Reserve * StepOf(unit), unit, weights);

    private static NextLoad Next(Goal goal, MeasureUnit unit, LastLoad last, List<double> weights)
    {
        var worst = last.Done.Min();
        var current = weights.LastOrDefault(weight => weight <= last.Kilograms, weights[0]);
        if (worst >= goal.Target)
        {
            var next = LoadProgression.Next(last.ToSession(), goal.Target, unit, weights);

            // The new weight may be a big step. Then it starts with fewer repetitions.
            return next.Kilograms > current
                ? next with { Amount = Math.Clamp(LoadStrength.AmountWith(LoadStrength.Of(last.Kilograms, worst, unit), next.Kilograms, unit), (goal.Target + 1) / 2, goal.Target) }
                : next;
        }

        var isHard = last.Effort == Effort.Hard;
        if (isHard && last.HasMissed && weights.Any(weight => weight < current))
        {
            return new NextLoad(weights.Last(weight => weight < current), goal.Target);
        }

        return new NextLoad(current, Math.Min(goal.Target, isHard ? worst : worst + StepOf(unit)));
    }

    private static double BestStrength(Goal goal, MeasureUnit unit) => LoadStrength.Of(goal.BestKilograms, goal.BestSet, unit);

    private static double TargetStrength(Goal goal, MeasureUnit unit) => LoadStrength.Of(goal.TargetKilograms!.Value, goal.Target, unit);

    private static int WeeksFor(double ratio, double weeklyGrowth) =>
        Math.Max(1, (int)Math.Ceiling(Math.Log(ratio) / Math.Log(1 + weeklyGrowth)));

    private static int StepOf(MeasureUnit unit) => unit == MeasureUnit.Seconds ? SecondStep : 1;

    private static PaceRules RulesOf(GoalPace pace) => pace == GoalPace.Fast ? Fast : Reliable;
}
