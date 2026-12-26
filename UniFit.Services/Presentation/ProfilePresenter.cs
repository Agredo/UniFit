using System.Globalization;
using AgredoApplication.SportScience.Estimation;
using AgredoApplication.SportScience.Profiles;
using UniFit.Models.Profile;
using UniFit.Services.Localization;
using UniFit.Services.Profile;
using UniFit.Services.Time;

namespace UniFit.Services.Presentation;

public sealed class ProfilePresenter(
    IProfileService profiles,
    EstimationEngine engine,
    ILocalizationService localization,
    TimeProvider time) : IProfilePresenter
{
    private const int OldestAge = 110;
    private const int YoungestAge = 10;

    public IReadOnlyList<FilterOption> SexOptions() => OptionsOf<Sex>("Sex");

    public IReadOnlyList<FilterOption> ActivityOptions() => OptionsOf<ActivityRating>("Activity");

    public async Task<ProfileOverview> GetAsync()
    {
        var profile = await profiles.GetAsync();
        var weights = await profiles.GetWeightsAsync();
        var input = new ProfileInput(
            Text(profile.BirthYear),
            profile.Sex?.ToString(),
            Text(profile.HeightCm),
            Text(weights.LastOrDefault()?.Kilograms),
            Text(profile.RestingHeartRate),
            Text(profile.MaximumHeartRate),
            profile.Activity?.ToString(),
            Text(profile.OtherEnduranceMinutes),
            profile.WeeklyTarget);
        return new ProfileOverview(
            input,
            engine.Evaluate(await profiles.GetBodyAsync()).Select(ToCard).ToList(),
            weights.Select(weight => weight.Kilograms).ToList());
    }

    public async Task<string?> SaveAsync(ProfileInput input)
    {
        var errors = new List<string>();
        var year = time.Today().Year;
        var birthYear = Read(input.BirthYear, "Profile_BirthYear", year - OldestAge, year - YoungestAge, errors);
        var height = Read(input.Height, "Profile_Height", 100, 250, errors);
        var weight = Read(input.Weight, "Profile_Weight", 30, 300, errors);
        var resting = Read(input.RestingHeartRate, "Profile_RestingHeartRate", 30, 120, errors);
        var maximum = Read(input.MaximumHeartRate, "Profile_MaximumHeartRate", 100, 230, errors);
        var minutes = Read(input.OtherMinutes, "Profile_OtherMinutes", 0, 3000, errors);
        if (errors.Count > 0)
        {
            return string.Join(Environment.NewLine, errors);
        }

        await profiles.SaveAsync(
            new UserProfile
            {
                BirthYear = (int?)birthYear,
                Sex = Enum.TryParse<Sex>(input.SexKey, out var sex) ? sex : null,
                HeightCm = height,
                RestingHeartRate = (int?)resting,
                MaximumHeartRate = (int?)maximum,
                Activity = Enum.TryParse<ActivityRating>(input.ActivityKey, out var activity) ? activity : null,
                OtherEnduranceMinutes = (int?)minutes,
                WeeklyTarget = input.WeeklyTarget,
            },
            weight);
        return null;
    }

    private MetricCard ToCard(MetricResult result)
    {
        var name = localization[$"Metric_{KeyOf(result.Metric)}"];
        if (result.Estimate is not { } estimate)
        {
            var missing = string.Join(", ", result.MissingFields.Select(field => localization[$"Field_{field}"]));
            return new MetricCard(name, localization["Metric_Open"], missing.Length > 0 ? localization.Format("Metric_Missing", missing) : localization["Metric_Unsuitable"]);
        }

        return new MetricCard(name, ValueOf(result.Metric, estimate), localization[$"Method_{estimate.MethodId.Replace('-', '_')}"]);
    }

    private string ValueOf(Metric metric, Estimate estimate) =>
        estimate.StandardError is { } error
            ? localization.Format($"MetricRange_{KeyOf(metric)}", Math.Round(estimate.Value - error), Math.Round(estimate.Value + error))
            : localization.Format($"MetricValue_{KeyOf(metric)}", (metric == Metrics.RestingEnergy ? Math.Round(estimate.Value / 10) * 10 : Math.Round(estimate.Value)).ToString("N0", localization.Culture));

    private static string KeyOf(Metric metric) => metric.Id.Replace('-', '_');

    private IReadOnlyList<FilterOption> OptionsOf<TEnum>(string prefix) where TEnum : struct, Enum =>
        [new FilterOption(null, localization["Profile_NoAnswer"]), .. Enum.GetValues<TEnum>().Select(value => new FilterOption(value.ToString(), localization[$"{prefix}_{value}"]))];

    private double? Read(string text, string nameKey, double minimum, double maximum, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // Both decimal signs are accepted, whatever the language of the app is.
        if (double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) && value >= minimum && value <= maximum)
        {
            return value;
        }

        errors.Add(localization.Format("Profile_OutOfRange", localization[nameKey], minimum.ToString(CultureInfo.InvariantCulture), maximum.ToString(CultureInfo.InvariantCulture)));
        return null;
    }

    private string Text(double? value) => value?.ToString("0.#", localization.Culture) ?? string.Empty;
}
