using System.Globalization;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Services.Localization;

namespace UniFit.Services.Exercises;

public sealed class ExerciseService(IContentCatalog content, ILocalizationService localization) : IExerciseService
{
    // The three classics come first, everything else follows alphabetically.
    private static readonly string[] Classics = ["situp", "pushup", "squat"];

    private readonly Lazy<Dictionary<string, Exercise>> byId = new(() => content.Exercises.ToDictionary(e => e.Id));

    private readonly Lazy<Dictionary<string, ExerciseGuide>> guides = new(() => content.Guides.ToDictionary(g => g.Id));

    public IReadOnlyList<Exercise> All => content.Exercises;

    public IReadOnlyList<EvidenceSource> AllSources => content.Sources;

    public IReadOnlyList<ScienceFact> AllFacts => content.Facts;

    public IReadOnlyList<Exercise> GoalCandidates =>
        content.Exercises
            .Where(e => e.Category is ExerciseCategory.UpperBody or ExerciseCategory.Core or ExerciseCategory.Legs or ExerciseCategory.Cardio)
            .Where(e => !e.PerSide && e.Load == LoadKind.None)
            .OrderByDescending(e => Classics.Contains(e.Id))
            .ThenBy(e => Array.IndexOf(Classics, e.Id))
            .ThenBy(e => localization.Pick(e.Name), StringComparer.Create(localization.Culture, ignoreCase: true))
            .ToList();

    public Exercise Get(string id) =>
        byId.Value.TryGetValue(id, out var exercise)
            ? exercise
            : throw new KeyNotFoundException($"Unknown exercise '{id}'.");

    public string NameOf(string id) => localization.Pick(Get(id).Name) ?? id;

    public IReadOnlyList<Exercise> Search(string? text, ExerciseCategory? category)
    {
        var compare = localization.Culture.CompareInfo;
        return content.Exercises
            .Where(e => category is null || e.Category == category)
            .Where(e => string.IsNullOrWhiteSpace(text)
                || compare.IndexOf(localization.Pick(e.Name) ?? e.Id, text.Trim(), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0)
            .ToList();
    }

    public ExerciseGuide GuideOf(Exercise exercise) => guides.Value.GetValueOrDefault(exercise.Id) ?? new ExerciseGuide { Id = exercise.Id };

    public IReadOnlyList<ScienceFact> FactsOf(Exercise exercise)
    {
        var ids = GuideOf(exercise).Facts;
        return content.Facts.Where(fact => ids.Contains(fact.Id)).ToList();
    }

    public IReadOnlyList<EvidenceSource> SourcesOf(Exercise exercise)
    {
        var ids = exercise.Sources.Concat(FactsOf(exercise).Select(fact => fact.SourceId)).ToHashSet();
        return content.Sources.Where(source => ids.Contains(source.Id)).ToList();
    }
}
