using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using UniFit.Models.Exercises;
using UniFit.Models.Plans;
using UniFit.Services.Equipment;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Presentation;
using UniFit.Services.Time;
using UniFit.Services.Training;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class PlanEditorPageViewModel : PageViewModel
{
    private readonly IPlanEditorService editor;
    private readonly IPlanGapService gaps;
    private readonly IWorkoutPlanner planner;
    private readonly IWorkoutTimeEstimator estimator;
    private readonly ICatalogPresenter catalog;
    private readonly IExercisePicker picker;
    private readonly IExerciseService exercises;
    private readonly IDisplayTextService texts;
    private readonly ILocalizationService localization;
    private readonly INavigationService navigation;
    private readonly IDialogService dialogs;
    private readonly TimeProvider time;
    private TrainingState? state;
    private IReadOnlyList<Muscle> missing = [];
    private string saved = string.Empty;

    public PlanEditorPageViewModel(
        IPlanEditorService editor,
        IPlanGapService gaps,
        IWorkoutPlanner planner,
        IWorkoutTimeEstimator estimator,
        ICatalogPresenter catalog,
        IExercisePicker picker,
        IExerciseService exercises,
        IDisplayTextService texts,
        ILocalizationService localization,
        INavigationService navigation,
        IDialogService dialogs,
        TimeProvider time)
    {
        this.editor = editor;
        this.gaps = gaps;
        this.planner = planner;
        this.estimator = estimator;
        this.catalog = catalog;
        this.picker = picker;
        this.exercises = exercises;
        this.texts = texts;
        this.localization = localization;
        this.navigation = navigation;
        this.dialogs = dialogs;
        this.time = time;

        var draft = editor.Draft;
        name = localization.Pick(draft.Name) ?? string.Empty;
        weeks = draft.Weeks;
        daysPerWeek = draft.DaysPerWeek;
        isAdaptive = draft.IsAdaptive();
        isSuggesting = StartsWithSuggestions = navigation.IsSuggesting();
    }

    /// <summary>The page was opened to close gaps, so it should show them right away.</summary>
    public bool StartsWithSuggestions { get; }

    [ObservableProperty]
    private string name;

    [ObservableProperty]
    private int weeks;

    [ObservableProperty]
    private int daysPerWeek;

    /// <summary>The numbers follow what the user can do. Switched off, they stay exactly as entered.</summary>
    [ObservableProperty]
    private bool isAdaptive;

    [ObservableProperty]
    private string durationText = string.Empty;

    /// <summary>That there is one workout per day, or empty with only one workout.</summary>
    [ObservableProperty]
    private string turnsText = string.Empty;

    /// <summary>What the plan leaves out, or empty.</summary>
    [ObservableProperty]
    private string gapText = string.Empty;

    /// <summary>There is something to compare with, an empty plan leaves out everything.</summary>
    [ObservableProperty]
    private bool hasExercises;

    /// <summary>The suggestions are open.</summary>
    [ObservableProperty]
    private bool isSuggesting;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAddAll))]
    private IReadOnlyList<GapRow> suggestions = [];

    /// <summary>What would need other equipment, or empty.</summary>
    [ObservableProperty]
    private string unreachableText = string.Empty;

    public bool CanAddAll => Suggestions.Count > 1;

    public ObservableCollection<PlanWorkoutRow> Workouts { get; } = [];

    public override async Task AppearingAsync()
    {
        // The page stays open while exercises are chosen or looked at.
        var isFirst = state is null;
        state = await planner.LoadAsync();
        if (isFirst)
        {
            foreach (var workout in editor.Draft.Workouts)
            {
                Workouts.Add(ToRow(workout));
            }

            saved = Snapshot();
            SaveCommand.NotifyCanExecuteChanged();
        }

        await RefreshAsync();
    }

    [RelayCommand]
    private Task AddWorkoutAsync()
    {
        Workouts.Add(ToRow(editor.CreateWorkout(Workouts.Count + 1)));
        return RefreshAsync();
    }

    [RelayCommand]
    private Task RemoveWorkoutAsync(PlanWorkoutRow workout)
    {
        Workouts.Remove(workout);
        return RefreshAsync();
    }

    [RelayCommand]
    private void ToggleWorkout(PlanWorkoutRow workout) => workout.IsExpanded = !workout.IsExpanded;

    [RelayCommand]
    private async Task AddExerciseAsync(PlanWorkoutRow workout)
    {
        if (await picker.PickAsync(missing: missing) is { } exerciseId)
        {
            workout.Items.Add(ToRow(editor.CreateItem(exerciseId)));
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private Task ToggleSuggestionsAsync()
    {
        IsSuggesting = !IsSuggesting;
        return RefreshAsync();
    }

    [RelayCommand]
    private Task AddSuggestionAsync(GapRow row)
    {
        AddWhereItFits(row.ExerciseId);
        return RefreshAsync();
    }

    [RelayCommand]
    private Task AddAllSuggestionsAsync()
    {
        foreach (var row in Suggestions)
        {
            AddWhereItFits(row.ExerciseId);
        }

        return RefreshAsync();
    }

    /// <summary>The exercise list, limited to the same muscles.</summary>
    [RelayCommand]
    private async Task ChooseForGapAsync(GapRow row)
    {
        if (await picker.PickAsync(muscles: row.Muscles, missing: missing) is { } exerciseId)
        {
            AddWhereItFits(exerciseId);
            await RefreshAsync();
        }
    }

    [RelayCommand]
    private void ToggleExercise(PlanItemRow item) => item.IsExpanded = !item.IsExpanded;

    [RelayCommand]
    private Task ShowExerciseAsync(PlanItemRow item) => navigation.LookAtExerciseAsync(item.ExerciseId);

    [RelayCommand]
    private Task RemoveExerciseAsync(PlanItemRow item)
    {
        FindWorkout(item)?.Items.Remove(item);
        return RefreshAsync();
    }

    [RelayCommand]
    private void MoveUp(PlanItemRow item) => Move(item, -1);

    [RelayCommand]
    private void MoveDown(PlanItemRow item) => Move(item, 1);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        // An own plan is already open below this page. Everything else has become a new plan.
        var isExisting = editor.IsExisting;
        var id = await editor.SaveAsync(Name, Weeks, DaysPerWeek, IsAdaptive, ToWorkouts());
        await navigation.NavigateBack();
        if (!isExisting)
        {
            await navigation.ShellNavigationTo(Routes.PlansRoot);
            await navigation.GoToAsync(Routes.PlanDetail, id);
        }
    }

    /// <summary>Goes back, but asks before changes get lost.</summary>
    [RelayCommand]
    private async Task LeaveAsync()
    {
        if (state is null
            || Snapshot() == saved
            || await dialogs.ConfirmAsync(localization["Editor_LeaveTitle"], localization["Editor_LeaveText"], localization["Editor_Discard"], localization["Editor_KeepEditing"]))
        {
            await navigation.NavigateBack();
        }
    }

    partial void OnIsAdaptiveChanged(bool value) => OnChanged();

    partial void OnDaysPerWeekChanged(int value) => OnChanged();

    private bool CanSave() => editor.CanSave(ToWorkouts());

    private void Move(PlanItemRow item, int offset)
    {
        if (FindWorkout(item) is not { } workout)
        {
            return;
        }

        var from = workout.Items.IndexOf(item);
        var to = from + offset;
        if (to >= 0 && to < workout.Items.Count)
        {
            workout.Items.Move(from, to);
        }
    }

    private async void OnChanged() => await RefreshAsync();

    /// <summary>Shows what the plan means for this user after every change.</summary>
    private async Task RefreshAsync()
    {
        if (state is not { } known)
        {
            return;
        }

        // First, because what a row says about its weight depends on it.
        foreach (var item in Workouts.SelectMany(workout => workout.Items))
        {
            item.IsAdaptive = IsAdaptive;
        }

        var plan = new TrainingPlan { Id = editor.Draft.Id, Weeks = Weeks, DaysPerWeek = DaysPerWeek, WeeklyIncreasePercent = IsAdaptive ? 1 : 0, Workouts = ToWorkouts() };
        var rested = known.Rested();
        var minutes = new List<int>();
        for (var index = 0; index < Workouts.Count; index++)
        {
            var (row, workout) = (Workouts[index], plan.Workouts[index]);
            row.Summary = localization.Format("Editor_WorkoutFacts", row.Rounds, row.RestSeconds);
            foreach (var (item, target) in row.Items.Zip(planner.TargetsOf(plan, workout, rested)))
            {
                item.Summary = texts.Target(target);
                item.IsSteered = target.Goal is not null;
                item.Bar = known.Inventory.OptionsFor(target.Load).FirstOrDefault(option => option.Kilograms == target.Kilograms) is { } option ? texts.Bar(option) : null;
            }

            row.TimeText = string.Empty;
            if (workout.Items.Count > 0)
            {
                minutes.Add(estimator.MinutesOf(planner.Build(plan, workout, rested), known.Records));
                row.TimeText = localization.Format("Plan_Minutes", minutes[^1]);
            }
        }

        HasExercises = minutes.Count > 0;
        DurationText = minutes.Count == 0
            ? localization["Editor_Empty"]
            : minutes.Min() == minutes.Max()
                ? localization.Format("Editor_Duration", minutes[0], WeekOf(minutes))
                : localization.Format("Editor_DurationRange", minutes.Min(), minutes.Max(), WeekOf(minutes));
        TurnsText = catalog.TurnsText(Workouts.Where(workout => workout.Items.Count > 0).Select(workout => workout.Name).ToList());
        SaveCommand.NotifyCanExecuteChanged();
        ShowGaps(await gaps.FindAsync(plan.Workouts), plan.Workouts);
    }

    private int WeekOf(IReadOnlyList<int> minutes) => (int)Math.Round(minutes.Average() * DaysPerWeek);

    private void ShowGaps(PlanGaps found, IReadOnlyList<PlanWorkout> workouts)
    {
        missing = found.Muscles;

        // Without being asked, only what a strength plan really lacks.
        var worthMentioning = found.Gaps.Where(gap => IsSuggesting || (found.ShouldBeBalanced && gap.IsWholeRegion)).ToList();
        GapText = worthMentioning.Count > 0
            ? localization.Format("Editor_Gap", string.Join(", ", worthMentioning.Select(gap => gap.IsWholeRegion ? texts.Region(gap.Region) : texts.Muscles(gap.Muscles))))
            : IsSuggesting ? localization["Gap_None"] : string.Empty;
        UnreachableText = IsSuggesting && found.Unreachable.Count > 0 ? localization.Format("Gap_NoEquipment", texts.Muscles(found.Unreachable)) : string.Empty;

        var rows = IsSuggesting && workouts.Count > 0 ? found.Exercises.Select(exercise => ToGapRow(exercise, workouts)).ToList() : [];
        if (!rows.Select(row => (row.ExerciseId, row.AddText)).SequenceEqual(Suggestions.Select(row => (row.ExerciseId, row.AddText))))
        {
            Suggestions = rows;
        }
    }

    private GapRow ToGapRow(GapExercise exercise, IReadOnlyList<PlanWorkout> workouts) => new(
        exercise.ExerciseId,
        exercises.NameOf(exercise.ExerciseId),
        texts.Muscles(exercise.Muscles),
        workouts.Count == 1 ? localization["Gap_Add"] : localization.Format("Gap_AddTo", localization.Pick(workouts[gaps.WorkoutFor(exercise.ExerciseId, workouts)].Name) ?? string.Empty),
        exercise.Muscles);

    private void AddWhereItFits(string exerciseId)
    {
        if (Workouts.Count > 0)
        {
            Workouts[gaps.WorkoutFor(exerciseId, ToWorkouts())].Items.Add(ToRow(editor.CreateItem(exerciseId)));
        }
    }

    private PlanWorkoutRow? FindWorkout(PlanItemRow item) => Workouts.FirstOrDefault(workout => workout.Items.Contains(item));

    private List<PlanWorkout> ToWorkouts() => Workouts.Select(workout => workout.ToWorkout()).ToList();

    private string Snapshot() => string.Join('\n', ToWorkouts()
        .SelectMany(workout => workout.Items
            .Select(item => $"{item.ExerciseId} {item.Amount} {item.KnownMax} {item.KnownKilograms}")
            .Prepend($"{localization.Pick(workout.Name)} {workout.Rounds} {workout.RestSeconds}"))
        .Prepend($"{Name} {Weeks} {DaysPerWeek} {IsAdaptive}"));

    private PlanWorkoutRow ToRow(PlanWorkout workout) =>
        new(localization.Pick(workout.Name) ?? string.Empty, workout.Rounds, workout.RestSeconds, workout.Items.Select(ToRow), OnChanged);

    private PlanItemRow ToRow(PlanItem item)
    {
        var exercise = exercises.Get(item.ExerciseId);
        var weights = exercise.Load == LoadKind.None
            ? []
            : state!.Inventory.OptionsFor(exercise.Load).Select(option => new WeightChoice(option.Kilograms, texts.WeightWithPlates(option, exercise.Load))).ToList();
        return new PlanItemRow(item, exercise, exercises.NameOf(exercise.Id), texts.UnitName(exercise), weights, localization["Editor_FindWeight"], LoadHistory.Last(state!.Records, exercise.Id)?.Kilograms, time.Today().DayNumber, OnChanged);
    }
}
