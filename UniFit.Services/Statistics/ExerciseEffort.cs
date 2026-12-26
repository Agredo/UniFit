using AgredoApplication.SportScience.Energy;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;

namespace UniFit.Services.Statistics;

/// <summary>Connects the exercise catalog of UniFit with the values the sport science package works with.</summary>
internal static class ExerciseEffort
{
    public static bool IsStrength(ExerciseCategory category) =>
        category is ExerciseCategory.UpperBody or ExerciseCategory.Core or ExerciseCategory.Legs or ExerciseCategory.Pilates;

    /// <summary>The compendium entry that comes closest to the category.</summary>
    public static double MetOf(Exercise exercise) => (exercise.Category switch
    {
        ExerciseCategory.Cardio => Compendium.CalisthenicsVigorous,
        ExerciseCategory.Core => Compendium.CalisthenicsLight,
        ExerciseCategory.Yoga => Compendium.YogaLight,
        ExerciseCategory.Pilates => Compendium.PilatesMat,
        _ => Compendium.CalisthenicsModerate,
    }).Met;

    /// <summary>
    /// The three answers after a workout on the 0 to 10 scale of the session RPE method:
    /// moderate (3), hard (5) and between very hard and maximal (8).
    /// </summary>
    public static double ExertionOf(Effort effort) => effort switch
    {
        Effort.Easy => 3,
        Effort.Right => 5,
        _ => 8,
    };
}
