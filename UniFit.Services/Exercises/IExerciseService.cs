using UniFit.Models.Exercises;

namespace UniFit.Services.Exercises;

public interface IExerciseService
{
    IReadOnlyList<Exercise> All { get; }
    Exercise Get(string id);
    IReadOnlyList<Exercise> Search(string? text, ExerciseCategory? category);

    /// <summary>Exercises that make sense as a daily target. One-sided ones are left out.</summary>
    IReadOnlyList<Exercise> GoalCandidates { get; }

    ExerciseGuide GuideOf(Exercise exercise);
    IReadOnlyList<ScienceFact> FactsOf(Exercise exercise);

    /// <summary>The studies of the exercise itself and of its findings.</summary>
    IReadOnlyList<EvidenceSource> SourcesOf(Exercise exercise);

    IReadOnlyList<ScienceFact> AllFacts { get; }
    IReadOnlyList<EvidenceSource> AllSources { get; }
    string NameOf(string id);
}
