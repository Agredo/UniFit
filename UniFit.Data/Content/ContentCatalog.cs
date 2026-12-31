using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using UniFit.Models.Exercises;
using UniFit.Models.Licenses;
using UniFit.Models.Plans;
using UniFit.Motion;

namespace UniFit.Data.Content;

public interface IContentCatalog
{
    IReadOnlyList<Exercise> Exercises { get; }
    IReadOnlyList<TrainingPlan> Plans { get; }
    IReadOnlyList<EvidenceSource> Sources { get; }
    IReadOnlyList<ExerciseGuide> Guides { get; }
    IReadOnlyList<ScienceFact> Facts { get; }
    LicenseCollection Licenses { get; }
}

/// <summary>
/// The built-in content. It ships as embedded JSON and never enters the database, so an app update can
/// change texts, plans and animations without a migration.
/// </summary>
public sealed class ContentCatalog : IContentCatalog, IMotionCatalog
{
    private readonly Lazy<List<Exercise>> exercises = new(() => Read("exercises.json", ContentJsonContext.Default.ListExercise));
    private readonly Lazy<List<TrainingPlan>> plans = new(() => Read("plans.json", ContentJsonContext.Default.ListTrainingPlan));
    private readonly Lazy<List<EvidenceSource>> sources = new(() => Read("sources.json", ContentJsonContext.Default.ListEvidenceSource));
    private readonly Lazy<List<ExerciseGuide>> guides = new(() => Read("guides.json", ContentJsonContext.Default.ListExerciseGuide));
    private readonly Lazy<List<ScienceFact>> facts = new(() => Read("facts.json", ContentJsonContext.Default.ListScienceFact));
    private readonly Lazy<LicenseCollection> licenses = new(() => Read("licenses.json", ContentJsonContext.Default.LicenseCollection));
    private readonly Lazy<List<MuscleShape>> muscles = new(() => Read("muscle-shapes.json", ContentJsonContext.Default.ListMuscleShape));
    private readonly Lazy<Dictionary<string, MotionClip>> clips = new(() =>
        Read("animations.json", ContentJsonContext.Default.ListMotionClip).ToDictionary(clip => clip.Id));

    public IReadOnlyList<Exercise> Exercises => exercises.Value;
    public IReadOnlyList<TrainingPlan> Plans => plans.Value;
    public IReadOnlyList<EvidenceSource> Sources => sources.Value;
    public IReadOnlyList<ExerciseGuide> Guides => guides.Value;
    public IReadOnlyList<ScienceFact> Facts => facts.Value;
    public LicenseCollection Licenses => licenses.Value;
    public IReadOnlyList<MuscleShape> MuscleShapes => muscles.Value;
    public IReadOnlyList<MotionClip> Clips => clips.Value.Values.ToList();

    public MotionClip? Find(string? id) => id is not null && clips.Value.TryGetValue(id, out var clip) ? clip : null;

    private static T Read<T>(string file, JsonTypeInfo<T> type)
    {
        using var stream = typeof(ContentCatalog).Assembly.GetManifestResourceStream($"UniFit.Content.{file}")
            ?? throw new InvalidOperationException($"Embedded content '{file}' is missing.");
        return JsonSerializer.Deserialize(stream, type)
            ?? throw new InvalidOperationException($"Embedded content '{file}' is empty.");
    }
}

// Source-generated, because reflection-based JSON is not available in trimmed iOS builds.
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(List<Exercise>))]
[JsonSerializable(typeof(List<TrainingPlan>))]
[JsonSerializable(typeof(List<EvidenceSource>))]
[JsonSerializable(typeof(List<ExerciseGuide>))]
[JsonSerializable(typeof(List<ScienceFact>))]
[JsonSerializable(typeof(List<MotionClip>))]
[JsonSerializable(typeof(List<MuscleShape>))]
[JsonSerializable(typeof(LicenseCollection))]
internal sealed partial class ContentJsonContext : JsonSerializerContext;
