using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>Large minus and plus buttons around a number. Easy to hit with sweaty hands.</summary>
public partial class AmountPicker : ContentView
{
    private const int DefaultMaximum = 999;

    public AmountPicker()
    {
        InitializeComponent();
        Step = 1;
        Maximum = DefaultMaximum;
        Update();
    }

    [BindableProperty(DefaultBindingMode = BindingMode.TwoWay, PropertyChangedMethodName = nameof(OnValueChanged))]
    public partial int Value { get; set; }

    [BindableProperty]
    public partial int Minimum { get; set; }

    [BindableProperty]
    public partial int Maximum { get; set; }

    [BindableProperty]
    public partial int Step { get; set; }

    /// <summary>Text for the current value, for example with its unit. Falls back to the plain number.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnValueChanged))]
    public partial string? DisplayText { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnValueChanged))]
    public partial Style? ButtonStyle { get; set; }

    /// <summary>Names of the buttons for screen readers.</summary>
    [BindableProperty(PropertyChangedMethodName = nameof(OnValueChanged))]
    public partial string? MinusDescription { get; set; }

    [BindableProperty(PropertyChangedMethodName = nameof(OnValueChanged))]
    public partial string? PlusDescription { get; set; }

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue) => ((AmountPicker)bindable).Update();

    private void OnMinusClicked(object? sender, EventArgs e) => Value = Math.Max(Minimum, Value - Step);

    private void OnPlusClicked(object? sender, EventArgs e) => Value = Math.Min(Maximum, Value + Step);

    private void Update()
    {
        if (ValueLabel is null)
        {
            return; // The generated properties can fire before InitializeComponent.
        }

        ValueLabel.Text = string.IsNullOrEmpty(DisplayText) ? Value.ToString() : DisplayText;
        if (ButtonStyle is { } style)
        {
            MinusButton.Style = style;
            PlusButton.Style = style;
        }

        SemanticProperties.SetDescription(MinusButton, MinusDescription);
        SemanticProperties.SetDescription(PlusButton, PlusDescription);
    }
}
