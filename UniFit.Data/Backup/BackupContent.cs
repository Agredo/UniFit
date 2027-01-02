using System.Text.Json;
using System.Text.Json.Serialization;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;
using UniFit.Models.Training;

namespace UniFit.Data.Backup;

/// <summary>
/// Everything the user has entered, as one JSON file. JSON instead of a copy of the database, so that the file
/// does not depend on the version of LiteDB, works on every platform and can be read without the app.
/// </summary>
public sealed class BackupContent
{
    public const string AppName = "UniFit";

    /// <summary>Raise it when an older app could no longer read the file correctly.</summary>
    public const int CurrentFormat = 1;

    public required string App { get; set; }
    public required int Format { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public BackupSettings Settings { get; set; } = new();
    public BackupSupport? Support { get; set; }
    public List<WorkoutRecord> Workouts { get; set; } = [];
    public List<Goal> Goals { get; set; } = [];
    public List<UserPlan> Plans { get; set; } = [];
    public List<ActivePlan> ActivePlans { get; set; } = [];
    public List<UserProfile> Profiles { get; set; } = [];
    public List<WeightEntry> Weights { get; set; } = [];
    public List<EquipmentItem> Equipment { get; set; } = [];
    public List<Reminder> Reminders { get; set; } = [];

    [JsonIgnore]
    public IReadOnlyList<IEntity> Entities =>
        [.. Workouts, .. Goals, .. Plans, .. ActivePlans, .. Profiles, .. Weights, .. Equipment, .. Reminders];

    /// <summary>Sorts the entities into the lists. The rest stays empty.</summary>
    public static BackupContent From(IReadOnlyList<IEntity> entities) => new()
    {
        App = AppName,
        Format = CurrentFormat,
        Workouts = [.. entities.OfType<WorkoutRecord>()],
        Goals = [.. entities.OfType<Goal>()],
        Plans = [.. entities.OfType<UserPlan>()],
        ActivePlans = [.. entities.OfType<ActivePlan>()],
        Profiles = [.. entities.OfType<UserProfile>()],
        Weights = [.. entities.OfType<WeightEntry>()],
        Equipment = [.. entities.OfType<EquipmentItem>()],
        Reminders = [.. entities.OfType<Reminder>()],
    };

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, BackupJsonContext.Default.BackupContent);

    /// <exception cref="JsonException">The file is not a backup, or it is damaged.</exception>
    public static async Task<BackupContent> ReadAsync(Stream stream)
    {
        using var document = await JsonDocument.ParseAsync(stream);

        // The app never writes null. In a list or a plan it would only show up much later, as a crash.
        if (HasNull(document.RootElement))
        {
            throw new JsonException("The file contains null.");
        }

        return document.Deserialize(BackupJsonContext.Default.BackupContent) ?? throw new JsonException("The file is empty.");
    }

    internal static bool HasNull(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Null => true,
        JsonValueKind.Object => element.EnumerateObject().Any(property => HasNull(property.Value)),
        JsonValueKind.Array => element.EnumerateArray().Any(HasNull),
        _ => false,
    };
}

/// <summary>The settings, except the switch for the internet: a file must not turn that on.</summary>
public sealed record BackupSettings
{
    public string? Language { get; set; }
    public bool? Haptics { get; set; }
    public bool? VoiceCues { get; set; }
    public bool? ReadExercises { get; set; }
    public bool? ReadMistakes { get; set; }
    public string? Figure { get; set; }
    public bool? GoldenFigure { get; set; }
}

/// <summary>That the user has supported the app. The stores do not remember one-time purchases.</summary>
public sealed record BackupSupport
{
    public bool? Once { get; set; }

    /// <summary>The end of the paid period of a subscription.</summary>
    public DateTimeOffset? Until { get; set; }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(BackupContent))]
internal sealed partial class BackupJsonContext : JsonSerializerContext;
