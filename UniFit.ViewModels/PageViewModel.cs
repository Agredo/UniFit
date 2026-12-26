using CommunityToolkit.Mvvm.ComponentModel;

namespace UniFit.ViewModels;

/// <summary>Base of all page view models. Pages forward their lifecycle to it.</summary>
public abstract class PageViewModel : ObservableObject
{
    public virtual Task AppearingAsync() => Task.CompletedTask;

    public virtual void Disappearing()
    {
    }
}
