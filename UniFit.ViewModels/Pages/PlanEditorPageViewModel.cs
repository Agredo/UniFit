using System.Collections.ObjectModel;
using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UniFit.Models.Plans;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Pages;

public partial class PlanEditorPageViewModel : PageViewModel
{
    private readonly IPlanEditorService editor;
    private readonly IExercisePicker picker;
    private readonly IExerciseService exercises;
    private readonly IDisplayTextService texts;
    private readonly ILocalizationService localization;
    private readonly INavigationService navigation;

    public PlanEditorPageViewModel(
        IPlanEditorService editor,
        IExercisePicker picker,
        IExerciseService exercises,
        IDisplayTextService texts,
        ILocalizationService localization,
        INavigationService navigation)
    {
        this.editor = editor;
        this.picker = picker;
        this.exercises = exercises;
        this.texts = texts;
        this.localization = localization;
        this.navigation = navigation;

        var draft = editor.Draft;
        name = localization.Pick(draft.Name) ?? string.Empty;
        weeks = draft.Weeks;
        daysPerWeek = draft.DaysPerWeek;
        increaseWeekly = draft.WeeklyIncreasePercent > 0;
        Workouts = new(draft.Workouts.Select(ToRow));
    }

    [ObservableProperty]
    private string name;

    [ObservableProperty]
    private int weeks;

    [ObservableProperty]
    private int daysPerWeek;

    [ObservableProperty]
    private bool increaseWeekly;

    public ObservableCollection<PlanWorkoutRow> Workouts { get; }

    [RelayCommand]
    private void AddWorkout()
    {
        Workouts.Add(ToRow(editor.CreateWorkout(Workouts.Count + 1)));
        SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void RemoveWorkout(PlanWorkoutRow workout)
    {
        Workouts.Remove(workout);
        SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task AddExerciseAsync(PlanWorkoutRow workout)
    {
        if (await picker.PickAsync() is { } exerciseId)
        {
            workout.Items.Add(ToRow(editor.CreateItem(exerciseId)));
            SaveCommand.NotifyCanExecuteChanged();
        }
    }

    [RelayCommand]
    private Task ShowExerciseAsync(PlanItemRow item) => navigation.LookAtExerciseAsync(item.ExerciseId);

    [RelayCommand]
    private void RemoveExercise(PlanItemRow item)
    {
        FindWorkout(item)?.Items.Remove(item);
        SaveCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void MoveUp(PlanItemRow item) => Move(item, -1);

    [RelayCommand]
    private void MoveDown(PlanItemRow item) => Move(item, 1);

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        await editor.SaveAsync(Name, Weeks, DaysPerWeek, IncreaseWeekly, ToWorkouts());
        await navigation.ShellNavigationTo(Routes.PlansRoot);
    }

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

    private PlanWorkoutRow? FindWorkout(PlanItemRow item) => Workouts.FirstOrDefault(workout => workout.Items.Contains(item));

    private List<PlanWorkout> ToWorkouts() => Workouts.Select(workout => workout.ToWorkout()).ToList();

    private PlanWorkoutRow ToRow(PlanWorkout workout) =>
        new(localization.Pick(workout.Name) ?? string.Empty, workout.Rounds, workout.RestSeconds, workout.Items.Select(ToRow));

    private PlanItemRow ToRow(PlanItem item)
    {
        var exercise = exercises.Get(item.ExerciseId);
        return new PlanItemRow(exercise.Id, exercises.NameOf(exercise.Id), texts.UnitName(exercise), item.Amount);
    }
}
