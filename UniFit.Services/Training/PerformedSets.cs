using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;

namespace UniFit.Services.Training;

/// <summary>Turns logged sets into sets that can be compared with a goal.</summary>
public static class PerformedSets
{
    private const int Sides = 2;

    public static IReadOnlyList<PerformedSet> Of(IEnumerable<SetRecord> sets, Exercise exercise)
    {
        var own = sets.Where(set => set.ExerciseId == exercise.Id);
        return exercise.PerSide
            ? own.Chunk(Sides)
                .Where(sides => sides.Length == Sides) // One side alone says nothing about the other.
                .Select(sides => new PerformedSet(sides.Min(set => set.Done), sides.Min(set => set.Kilograms)))
                .ToList()
            : own.Select(set => new PerformedSet(set.Done, set.Kilograms)).ToList();
    }
}
