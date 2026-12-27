namespace UniFit.Services.Guidance;

/// <summary>The first start: asks the questions and sets the app up with the answers.</summary>
public interface IWelcomeService
{
    /// <summary>Does nothing for people who already saw it or already train with the app.</summary>
    Task ShowIfDueAsync();

    /// <summary>Shows the questions, the tour and the first steps again.</summary>
    Task ShowAgainAsync();
}
