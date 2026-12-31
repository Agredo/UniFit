namespace UniFit.Services.Support;

public enum SupportInterval
{
    Once,
    Month,
    Year,
}

/// <summary>What people can buy to support the app. <paramref name="Id"/> is the product id in Partner Center.</summary>
public sealed record SupportProduct(string Id, SupportInterval Interval)
{
    public static IReadOnlyList<SupportProduct> All { get; } =
    [
        new("support_small", SupportInterval.Once),
        new("support_medium", SupportInterval.Once),
        new("support_large", SupportInterval.Once),
        new("support_monthly", SupportInterval.Month),
        new("support_yearly", SupportInterval.Year),
    ];

    public bool IsSubscription => Interval != SupportInterval.Once;
}
