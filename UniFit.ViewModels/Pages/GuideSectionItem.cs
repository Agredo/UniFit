using CommunityToolkit.Mvvm.ComponentModel;
using UniFit.Services.Presentation;

namespace UniFit.ViewModels.Pages;

/// <summary>One section on the page. It lights up while it is read aloud.</summary>
public partial class GuideSectionItem(GuideSection section, int index) : ObservableObject
{
    public GuideSection Section { get; } = section;

    public int Index { get; } = index;

    [ObservableProperty]
    private bool isReading;
}
