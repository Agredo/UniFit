using AgredoApplication.SportScience.Energy;
using AgredoApplication.SportScience.Estimation;
using AgredoApplication.SportScience.Evidence;
using AgredoApplication.SportScience.Guidelines;
using AgredoApplication.SportScience.Load;
using AgredoApplication.SportScience.Profiles;
using AgredoApplication.SportScience.Trends;
using AgredoApplication.SportScience.Volume;
using UniFit.Data.Content;
using Xunit;

namespace UniFit.Tests;

public class SportScienceTests
{
    private static readonly BodyProfile Complete = new()
    {
        Age = 40, Sex = Sex.Male, HeightCm = 180, WeightKg = 80, RestingHeartRate = 60, Activity = ActivityRating.VigorousUpToOneHour,
    };

    private readonly EstimationEngine engine = EstimationEngine.CreateDefault();

    [Fact]
    public void A_complete_profile_uses_the_published_equations()
    {
        Assert.Equal((10 * 80) + (6.25 * 180) - (5 * 40) + 5, ValueOf(Metrics.RestingEnergy, Complete), 3);
        Assert.Equal(180, ValueOf(Metrics.MaximumHeartRate, Complete), 3);

        // 56.363 + 1.921 * 5 - 0.381 * 40 - 0.754 * 24.691 + 10.987
        Assert.Equal(43.098, ValueOf(Metrics.Vo2Max, Complete), 2);
    }

    [Fact]
    public void Women_get_their_own_constant()
    {
        var difference = ValueOf(Metrics.RestingEnergy, Complete) - ValueOf(Metrics.RestingEnergy, Complete with { Sex = Sex.Female });
        Assert.Equal(166, difference, 3);
    }

    [Fact]
    public void Less_information_means_a_rougher_method_and_none_names_what_is_missing()
    {
        var rough = engine.Evaluate(Metrics.RestingEnergy, new BodyProfile { WeightKg = 80 });
        Assert.Equal("mifflin-weight", rough.Estimate!.MethodId);

        var open = engine.Evaluate(Metrics.Vo2Max, new BodyProfile { Age = 40, Sex = Sex.Female, HeightCm = 170 });
        Assert.Null(open.Estimate);
        Assert.Equal(new[] { ProfileField.Weight, ProfileField.Activity }, open.MissingFields);

        Assert.Equal(new[] { ProfileField.Age }, engine.Evaluate(Metrics.MaximumHeartRate, new BodyProfile()).MissingFields);
    }

    [Fact]
    public void The_pulse_method_is_only_used_for_well_trained_men()
    {
        Assert.Equal("jackson-bmi", engine.Evaluate(Metrics.Vo2Max, Complete).Estimate!.MethodId);
        var trained = Complete with { Activity = ActivityRating.VigorousOverThreeHours };
        Assert.Equal("heart-rate-ratio", engine.Evaluate(Metrics.Vo2Max, trained).Estimate!.MethodId);
        Assert.Equal("jackson-bmi", engine.Evaluate(Metrics.Vo2Max, trained with { Sex = Sex.Female }).Estimate!.MethodId);
    }

    [Fact]
    public void Minors_get_no_estimates() =>
        Assert.All(engine.Evaluate(Complete with { Age = 15 }), result => Assert.Null(result.Estimate));

    [Fact]
    public void A_measured_value_beats_every_formula() =>
        Assert.Equal(192, ValueOf(Metrics.MaximumHeartRate, Complete with { MaximumHeartRate = 192 }));

    [Fact]
    public void Energy_load_volume_and_guideline_follow_their_definitions()
    {
        Assert.Equal(3.8 * 3.5 * 80 / 200 * 30, ActivityEnergy.Kilocalories(3.8, 80, TimeSpan.FromMinutes(30)), 6);
        Assert.Equal(150, SessionLoad.Of(5, TimeSpan.FromMinutes(30)));
        Assert.Equal(new[] { VolumeBand.None, VolumeBand.Low, VolumeBand.Medium, VolumeBand.High }, new[] { 0, 4.5, 5, 10 }.Select(WeeklyVolume.BandOf));

        var progress = WhoGuideline.Assess(new ActivityWeek(50, 50, 2));
        Assert.Equal(150, progress.EquivalentMinutes);
        Assert.True(progress.IsMet);
    }

    [Fact]
    public void A_trend_finds_the_growth_and_a_range_around_the_target_date()
    {
        // 10 % per week with a little noise.
        var points = Enumerable.Range(0, 6).Select(week => new PerformancePoint(week * 7, 20 * Math.Pow(1.1, week) * (week % 2 == 0 ? 1.01 : .99)));
        var trend = PerformanceTrend.Fit(points)!;
        Assert.InRange(trend.WeeklyGrowth, .09, .11);
        var weeks = trend.WeeksUntil(50)!.Value;
        Assert.True(weeks.Fast < weeks.Slow);
        Assert.InRange(Math.Log(50 / trend.Current) / Math.Log(1.1), weeks.Fast, weeks.Slow);
    }

    [Fact]
    public void Too_few_or_unclear_results_give_no_forecast()
    {
        Assert.Null(PerformanceTrend.Fit([new(0, 10), new(7, 11), new(14, 12)]));
        var unclear = PerformanceTrend.Fit([new(0, 20), new(7, 12), new(14, 25), new(21, 14), new(28, 20)])!;
        Assert.Null(unclear.WeeksUntil(50));
    }

    [Fact]
    public void Every_reference_is_listed_in_the_app()
    {
        var urls = new ContentCatalog().Sources.ToDictionary(source => source.Id, source => source.Url);
        Assert.All(References.All, reference => Assert.Equal(reference.Url, urls[reference.Id]));
    }

    private double ValueOf(Metric metric, BodyProfile profile) => engine.Evaluate(metric, profile).Estimate!.Value;
}
