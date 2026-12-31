using System.Windows.Input;
using CommunityToolkit.Maui;

namespace UniFit.Maui.Controls;

/// <summary>A card that leads somewhere: an icon, what it is about, and an arrow. All of it can be tapped.</summary>
public partial class MenuCard : ContentView
{
    public MenuCard() => InitializeComponent();

    [BindableProperty]
    public partial ImageSource? Icon { get; set; }

    [BindableProperty]
    public partial string? Title { get; set; }

    [BindableProperty]
    public partial string? Text { get; set; }

    [BindableProperty]
    public partial ICommand? Command { get; set; }
}
