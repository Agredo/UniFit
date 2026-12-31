using AgredoApplication.Maui.Onboarding;
using AgredoApplication.Maui.Tutorial;
using AgredoApplication.Maui.WhatsNew;
using AgredoApplication.WhatsNew;
using UniFit.Maui.Controls.Figure;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;

namespace UniFit.Maui;

/// <summary>Gives the onboarding, the tutorials and the release notes the look of UniFit. Their content is in <c>UniFit.Services.Guidance</c>.</summary>
internal static class GuidanceSetup
{
    private const string Regular = "OpenSansRegular";
    private const string Semibold = "OpenSansSemibold";

    // The same values as in Colors.xaml, which is not loaded yet at this point.
    private static readonly Color Surface = Color.FromArgb("#0C120E");
    private static readonly Color Card = Color.FromArgb("#182119");
    private static readonly Color CardAlt = Color.FromArgb("#1F2A22");
    private static readonly Color Stroke = Color.FromArgb("#2A382E");
    private static readonly Color Text = Color.FromArgb("#F2F7F3");
    private static readonly Color SecondaryText = Color.FromArgb("#A9B8AC");
    private static readonly Color Accent = Color.FromArgb("#4DE790");
    private static readonly Color AccentDim = Color.FromArgb("#2E7D54");
    private static readonly Color AccentSoft = Color.FromArgb("#1B3A29");
    private static readonly Color OnAccent = Color.FromArgb("#06130B");

    public static MauiAppBuilder UseUniFitGuidance(this MauiAppBuilder builder) => builder
        .UseAgredoOnboarding(options =>
        {
            options.Theme = new OnboardingTheme
            {
                Background = Surface,
                Surface = Card,
                SelectedSurface = AccentSoft,
                Stroke = Stroke,
                Text = Text,
                SecondaryText = SecondaryText,
                Accent = Accent,
                OnAccent = OnAccent,
                FontFamily = Regular,
                TitleFontFamily = Semibold,
            };
            options.DarkTheme = null;

            // A visual is the id of an exercise.
            options.CreateVisual = (name, _) => new ExerciseFigureView { ClipId = name };
        })
        .UseAgredoTutorial(
            services => UniFitTutorials.Create(services.GetRequiredService<ILocalizationService>()),
            options =>
            {
                options.Theme = new TutorialTheme
                {
                    Surface = CardAlt,
                    Stroke = AccentDim, // Keeps a tip apart from the cards behind it.
                    Text = Text,
                    SecondaryText = SecondaryText,
                    Accent = Accent,
                    OnAccent = OnAccent,
                    FontFamily = Regular,
                    TitleFontFamily = Semibold,
                    CornerRadius = 18,
                };
                options.DarkTheme = null;
            })
        .UseAgredoWhatsNew(() => ReleaseNotes.FromResource(typeof(WelcomeService).Assembly, "whats-new.json"), options =>
        {
            options.Theme = new WhatsNewTheme
            {
                Scrim = Color.FromArgb("#CC060A07"),
                Surface = Card,
                Stroke = Stroke,
                Text = Text,
                SecondaryText = SecondaryText,
                Accent = Accent,
                OnAccent = OnAccent,
                FontFamily = Regular,
                TitleFontFamily = Semibold,
            };
            options.DarkTheme = null;
        });
}
