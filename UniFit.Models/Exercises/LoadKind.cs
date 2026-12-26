namespace UniFit.Models.Exercises;

/// <summary>What is held in an exercise.</summary>
public enum LoadKind
{
    None,

    /// <summary>One dumbbell or kettlebell.</summary>
    Single,

    /// <summary>Two dumbbells or kettlebells of the same weight, one per hand.</summary>
    Pair,
    Barbell,
    CurlBar,
    Kettlebell,
}
