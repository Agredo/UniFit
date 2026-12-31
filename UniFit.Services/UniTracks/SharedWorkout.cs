using System.Text.Json.Serialization;
using AgredoApplication.AppBridge;

namespace UniFit.Services.UniTracks;

/// <summary>
/// All that UniTracks gets to know about a finished workout. UniTracks has the same type, and the names must not change
/// on either side.
/// </summary>
/// <param name="Id">Keeps a workout from counting twice, also after syncing two devices.</param>
/// <param name="Seconds">How long it took, without the time a forgotten workout was left open.</param>
public sealed record SharedWorkout(Guid Id, DateTimeOffset FinishedAt, int Seconds);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SharedWorkout))]
internal sealed partial class SharedWorkoutJson : JsonSerializerContext;

public static class AppLink
{
    /// <summary>This app, as others find it.</summary>
    public const string UniFit = "com.agredoapplication.unifit";

    public const string UniTracks = "com.agredoapplication.unitracks";

    /// <summary>The app group on Apple devices.</summary>
    public const string AppleGroup = "group.com.agredoapplication.shared";

    public static readonly BridgeChannel<SharedWorkout> Workouts = new("workouts", SharedWorkoutJson.Default.SharedWorkout);
}
