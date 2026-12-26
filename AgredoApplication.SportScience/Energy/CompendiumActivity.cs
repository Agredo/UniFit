namespace AgredoApplication.SportScience.Energy;

/// <summary>An entry of the 2024 Adult Compendium. One MET is the energy use at rest.</summary>
public sealed record CompendiumActivity(string Code, double Met);

/// <summary>The entries needed for training with the own body weight.</summary>
public static class Compendium
{
    public static readonly CompendiumActivity CalisthenicsLight = new("02024", 2.8);
    public static readonly CompendiumActivity CalisthenicsModerate = new("02022", 3.8);
    public static readonly CompendiumActivity CalisthenicsVigorous = new("02020", 7.5);
    public static readonly CompendiumActivity BodyWeightHighIntensity = new("02057", 6.5);
    /// <summary>Multiple exercises with 8 to 15 repetitions.</summary>
    public static readonly CompendiumActivity WeightTraining = new("02054", 3.5);
    public static readonly CompendiumActivity PilatesMat = new("02103", 1.8);

    /// <summary>Workout videos such as yoga and stretching, light effort.</summary>
    public static readonly CompendiumActivity YogaLight = new("02140", 2.5);
}
