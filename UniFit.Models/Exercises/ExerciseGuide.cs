namespace UniFit.Models.Exercises;

/// <summary>The detailed part of an exercise: more mistakes, hints for both ends of the scale and science.</summary>
public sealed class ExerciseGuide
{
    /// <summary>The id of the exercise.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Further mistakes; the most common one is <see cref="Exercise.Mistake"/>.</summary>
    public Dictionary<string, string[]> Mistakes { get; set; } = [];

    public Dictionary<string, string> Beginner { get; set; } = [];
    public Dictionary<string, string> Advanced { get; set; } = [];

    /// <summary>Ids of the <see cref="ScienceFact"/> entries that fit this exercise.</summary>
    public List<string> Facts { get; set; } = [];
}

/// <summary>One finding in plain words. It always names the study it comes from.</summary>
public sealed class ScienceFact
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Id of the <see cref="EvidenceSource"/>.</summary>
    public string SourceId { get; set; } = string.Empty;

    public Dictionary<string, string> Text { get; set; } = [];
}
