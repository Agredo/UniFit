namespace UniFit.Models.Exercises;

/// <summary>A part of the body the way people talk about it. Every muscle belongs to exactly one.</summary>
public enum BodyRegion
{
    Chest,
    Back,
    Shoulders,
    Arms,
    Core,
    Hips,
    Legs,
}

public static class BodyRegions
{
    public static IReadOnlyList<Muscle> Muscles(this BodyRegion region) => region switch
    {
        BodyRegion.Chest => [Muscle.Chest],
        BodyRegion.Back => [Muscle.UpperBack, Muscle.Lats, Muscle.LowerBack],
        BodyRegion.Shoulders => [Muscle.Shoulders],
        BodyRegion.Arms => [Muscle.Biceps, Muscle.Triceps, Muscle.Forearms],
        BodyRegion.Core => [Muscle.Abs, Muscle.Obliques],
        BodyRegion.Hips => [Muscle.Glutes, Muscle.Abductors, Muscle.HipFlexors],
        BodyRegion.Legs => [Muscle.Quads, Muscle.Hamstrings, Muscle.Adductors, Muscle.Calves],
        _ => throw new ArgumentOutOfRangeException(nameof(region)),
    };
}
