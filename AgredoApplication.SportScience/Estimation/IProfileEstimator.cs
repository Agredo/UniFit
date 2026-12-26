using AgredoApplication.SportScience.Profiles;

namespace AgredoApplication.SportScience.Estimation;

/// <summary>One method to estimate one metric. Implement it to add a method or a metric.</summary>
public interface IProfileEstimator
{
    Metric Metric { get; }
    string MethodId { get; }

    /// <summary>The method with the highest priority wins when several can be used.</summary>
    int Priority { get; }

    IReadOnlyCollection<ProfileField> RequiredFields { get; }

    /// <summary>Whether the person belongs to the group the method was made for. Unknown fields should only rule it out when the result could mislead.</summary>
    bool IsSuitableFor(BodyProfile profile);

    /// <summary>Called only with all required fields present and a suitable person.</summary>
    Estimate Calculate(BodyProfile profile);
}
