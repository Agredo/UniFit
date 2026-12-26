using AgredoApplication.SportScience.Profiles;
using UniFit.Data.Repository;
using UniFit.Models.Profile;
using UniFit.Services.Time;

namespace UniFit.Services.Profile;

public sealed class ProfileService(IRepository repository, TimeProvider time) : IProfileService
{
    public async Task<UserProfile> GetAsync() =>
        await repository.FindAsync<UserProfile>(UserProfile.SingleId) ?? new UserProfile();

    public async Task SaveAsync(UserProfile profile, double? weightKg)
    {
        await repository.SaveAsync(profile);
        if (weightKg is not { } weight)
        {
            return;
        }

        var weights = await GetWeightsAsync();
        if (weights.Count > 0 && weights[^1].Kilograms == weight)
        {
            return;
        }

        var today = time.Today().DayNumber;
        var entry = weights.FirstOrDefault(w => w.Day == today) ?? new WeightEntry { Day = today };
        entry.Kilograms = weight;
        await repository.SaveAsync(entry);
    }

    public async Task<IReadOnlyList<WeightEntry>> GetWeightsAsync() =>
        (await repository.GetAllAsync<WeightEntry>()).OrderBy(weight => weight.Day).ToList();

    public async Task<BodyProfile> GetBodyAsync()
    {
        var profile = await GetAsync();
        return new BodyProfile
        {
            Age = profile.BirthYear is { } year ? time.Today().Year - year : null,
            Sex = profile.Sex,
            HeightCm = profile.HeightCm,
            WeightKg = (await GetWeightsAsync()).LastOrDefault()?.Kilograms,
            RestingHeartRate = profile.RestingHeartRate,
            MaximumHeartRate = profile.MaximumHeartRate,
            Activity = profile.Activity,
        };
    }

    public async Task DeleteAsync()
    {
        await repository.DeleteAsync<UserProfile>(UserProfile.SingleId);
        foreach (var weight in await GetWeightsAsync())
        {
            await repository.DeleteAsync<WeightEntry>(weight.Id);
        }
    }
}
