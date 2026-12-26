namespace AgredoApplication.SportScience.Evidence;

/// <summary>A publication a calculation is based on.</summary>
public sealed record Citation(string Id, string Authors, int Year, string Title, string Url);
