using AgredoApplication.SportScience.Profiles;
using UniFit.Models.Profile;

namespace UniFit.Services.Profile;

public interface IProfileService
{
    Task<UserProfile> GetAsync();

    /// <param name="profile">The changed profile.</param>
    /// <param name="weightKg">Today's weight; null leaves the history as it is.</param>
    Task SaveAsync(UserProfile profile, double? weightKg);

    /// <summary>All weights, oldest first.</summary>
    Task<IReadOnlyList<WeightEntry>> GetWeightsAsync();

    /// <summary>The profile in the form the calculations need.</summary>
    Task<BodyProfile> GetBodyAsync();

    /// <summary>Removes everything the user entered about themselves. Workouts stay.</summary>
    Task DeleteAsync();
}
