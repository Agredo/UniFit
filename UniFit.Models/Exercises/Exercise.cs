using UniFit.Models.Equipment;

namespace UniFit.Models.Exercises;

/// <summary>
/// One catalog entry. Texts are keyed by two-letter language code, so a new language only needs
/// another key in <c>exercises.json</c>. The id is also the id of the motion clip.
/// </summary>
public sealed class Exercise
{
    public string Id { get; set; } = string.Empty;
    public ExerciseCategory Category { get; set; }

    /// <summary>1 = beginner, 2 = intermediate, 3 = advanced.</summary>
    public int Level { get; set; } = 1;

    public MeasureUnit Measure { get; set; }

    /// <summary>True when each side is trained on its own.</summary>
    public bool PerSide { get; set; }

    /// <summary>What is held. <see cref="LoadKind.None"/> for exercises with the own body weight.</summary>
    public LoadKind Load { get; set; }

    /// <summary>What else has to be there, for example a bench.</summary>
    public List<EquipmentType> Needs { get; set; } = [];

    public List<Muscle> PrimaryMuscles { get; set; } = [];
    public List<Muscle> SecondaryMuscles { get; set; } = [];
    public EffectRating Rating { get; set; } = new();

    public Dictionary<string, string> Name { get; set; } = [];
    public Dictionary<string, string> Summary { get; set; } = [];
    public Dictionary<string, string[]> Steps { get; set; } = [];
    public Dictionary<string, string> Mistake { get; set; } = [];

    /// <summary>Id of an easier variation, used when the target exercise is still too hard.</summary>
    public string? Easier { get; set; }

    public string? Harder { get; set; }

    /// <summary>Ids of the <see cref="EvidenceSource"/> entries that support this exercise.</summary>
    public List<string> Sources { get; set; } = [];
}

/// <summary>Editorial 0-5 rating of what an exercise is good for. Not a measured value.</summary>
public sealed class EffectRating
{
    public int Strength { get; set; }
    public int Cardio { get; set; }
    public int Mobility { get; set; }
}

public sealed class EvidenceSource
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Authors { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Url { get; set; } = string.Empty;
    public Dictionary<string, string> Finding { get; set; } = [];
}
