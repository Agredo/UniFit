using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.Tutorial;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Services.Feedback;
using UniFit.Services.Guidance;
using UniFit.Services.Presentation;
using UniFit.Services.Settings;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class ExerciseDetailPageViewModel : PageViewModel
{
    private readonly ICatalogPresenter catalog;
    private readonly IGuidePresenter guides;
    private readonly IGuideReader reader;
    private readonly IWorkoutStarter starter;
    private readonly INavigationService navigation;
    private readonly ITutorialEngine tutorial;
    private readonly IAppSettings settings;
    private readonly bool isOnlyLooking;

    public ExerciseDetailPageViewModel(ICatalogPresenter catalog, IGuidePresenter guides, IGuideReader reader, IWorkoutStarter starter, INavigationService navigation, ITutorialEngine tutorial, IAppSettings settings)
    {
        this.catalog = catalog;
        this.guides = guides;
        this.reader = reader;
        this.starter = starter;
        this.navigation = navigation;
        this.tutorial = tutorial;
        this.settings = settings;
        detail = catalog.Exercise(navigation.GetId());
        isOnlyLooking = navigation.IsOnlyLooking();
        sections = SectionsOf(detail);
        isAutomatic = reader.IsAutomatic;
        reader.Changed += (_, _) => ShowReading();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEasier), nameof(HasHarder), nameof(HasPrimary), nameof(CanCreateGoal), nameof(CanTrain))]
    private ExerciseDetail detail;

    [ObservableProperty]
    private IReadOnlyList<GuideSectionItem> sections;

    [ObservableProperty]
    private bool isMissingEquipment;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSilent))]
    private bool isReading;

    [ObservableProperty]
    private bool cannotSpeak;

    [ObservableProperty]
    private bool isAutomatic;

    public bool IsSilent => !IsReading;

    public bool HasEasier => Detail.Easier is not null;

    public bool HasHarder => Detail.Harder is not null;

    public bool HasPrimary => Detail.PrimaryText.Length > 0;

    public bool CanTrain => Detail.HasWeight && !isOnlyLooking;

    public bool CanCreateGoal => !isOnlyLooking && catalog.GoalCandidates().Any(card => card.Id == Detail.Card.Id);

    public override async Task AppearingAsync()
    {
        reader.Open(Detail.Card.Id, Sections.Select(SpokenOf).ToList());
        IsMissingEquipment = !isOnlyLooking && await catalog.IsMissingEquipmentAsync(Detail.Card.Id);
        if (reader.IsReading)
        {
            tutorial.Report(GuidanceEvents.ExerciseRead); // It started by itself.
        }

        tutorial.Report(GuidanceEvents.ExerciseOpened);
    }

    public override void Disappearing() => reader.Stop();

    [RelayCommand]
    private void Read()
    {
        reader.Read();
        tutorial.Report(GuidanceEvents.ExerciseRead);
    }

    [RelayCommand]
    private void ReadFrom(GuideSectionItem item) => reader.Read(item.Index);

    [RelayCommand]
    private void StopReading() => reader.Stop();

    [RelayCommand]
    private Task ShowSourceAsync(SourceCard source) => navigation.GoToAsync(Routes.Source, source.Id);

    [RelayCommand]
    private async Task ShowAsync(ExerciseCard? card)
    {
        if (card is not null)
        {
            Detail = catalog.Exercise(card.Id);
            Sections = SectionsOf(Detail);
            await AppearingAsync();
        }
    }

    [RelayCommand]
    private async Task TrainAsync()
    {
        await starter.StartExerciseAsync(Detail.Card.Id);
        await navigation.GoToAsync(Routes.Workout);
    }

    [RelayCommand]
    private Task OpenEquipmentAsync() => navigation.GoToAsync(Routes.EquipmentRoot);

    [RelayCommand]
    private Task CreateGoalAsync() => navigation.GoToAsync(Routes.GoalEditor, Detail.Card.Id);

    /// <summary>A section without lines is passed over.</summary>
    private IReadOnlyList<string> SpokenOf(GuideSectionItem item) =>
        item.Section.Part == GuidePart.Mistakes && !settings.ReadMistakes ? [] : item.Section.Spoken;

    partial void OnIsAutomaticChanged(bool value) => reader.IsAutomatic = value;

    private IReadOnlyList<GuideSectionItem> SectionsOf(ExerciseDetail exercise) =>
        guides.Guide(exercise.Card.Id).Select((section, index) => new GuideSectionItem(section, index)).ToList();

    private void ShowReading()
    {
        IsReading = reader.IsReading;
        CannotSpeak = reader.HasFailed;
        foreach (var item in Sections)
        {
            item.IsReading = item.Index == reader.Section;
        }
    }
}
