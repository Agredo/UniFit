using System.Globalization;

namespace UniFit.Services;

/// <summary>Reads numbers people type. Both decimal signs are accepted, whatever the language of the app is.</summary>
internal static class NumberInput
{
    /// <returns>False when the text is no number or outside the limits.</returns>
    public static bool TryParse(string? text, double minimum, double maximum, out double value) =>
        double.TryParse((text ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
        && value >= minimum
        && value <= maximum;
}
