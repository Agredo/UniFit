namespace UniFit.Models.Equipment;

/// <summary>What a drawing of a loaded bar shows.</summary>
/// <param name="BarText">Weight of the bar without plates.</param>
/// <param name="Side">The plates on each side, from the inside out.</param>
/// <param name="Formula">How the weight comes about, for example "2.65 kg bar + 2 × 5 kg = 12.65 kg".</param>
public sealed record BarPicture(string BarText, IReadOnlyList<BarPlates> Side, string Formula);

/// <param name="Kilograms">Weight of one plate.</param>
/// <param name="Count">How many of them are on each side.</param>
/// <param name="Text">What to write below them.</param>
public sealed record BarPlates(double Kilograms, int Count, string Text);
