using UniFit.Models.Exercises;

namespace UniFit.Services.Exercises;

public interface IExerciseService
{
    IReadOnlyList<Exercise> All { get; }
    Exercise Get(string id);
    IReadOnlyList<Exercise> Search(string? text, ExerciseCategory? category);

    /// <summary>Exercises that make sense as a daily target. One-sided ones are left out.</summary>
    IReadOnlyList<Exercise> GoalCandidates { get; }

    IReadOnlyList<EvidenceSource> SourcesOf(Exercise exercise);
    IReadOnlyList<EvidenceSource> AllSources { get; }
    string NameOf(string id);
}
