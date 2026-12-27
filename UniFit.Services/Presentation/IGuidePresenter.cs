namespace UniFit.Services.Presentation;

/// <summary>Turns an exercise into the sections that are shown and read aloud.</summary>
public interface IGuidePresenter
{
    IReadOnlyList<GuideSection> Guide(string exerciseId);

    SourceDetail Source(string sourceId);
}

public enum GuidePart { Overview, Steps, Breathing, Mistakes, Beginner, Advanced, Science }

/// <param name="Source">Set for findings: the study to look up.</param>
public sealed record GuideLine(string Mark, string Text, SourceCard? Source = null)
{
    public bool HasSource => Source is not null;
}

public sealed record GuideSection(GuidePart Part, string Title, IReadOnlyList<GuideLine> Lines)
{
    /// <summary>What is read aloud.</summary>
    public IReadOnlyList<string> Spoken => [Title + ".", .. Lines.Select(line => line.Text)];
}

/// <summary>A study with everything in the app that rests on it.</summary>
public sealed record SourceDetail(SourceCard Card, IReadOnlyList<string> Facts, IReadOnlyList<ExerciseCard> Exercises);
