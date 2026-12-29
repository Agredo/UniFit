using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using AgredoApplication.Tutorial;
using UniFit.Models.Plans;
using UniFit.Services.Exercises;
using UniFit.Services.Goals;
using UniFit.Services.Guidance;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Plans;

/// <summary>The questions around creating, starting and ending plans, the same on every page.</summary>
public sealed class PlanFlow(
    IPlanService plans,
    IPlanEditorService editor,
    IGoalService goals,
    IExerciseService exercises,
    ITutorialEngine tutorial,
    IDialogService dialogs,
    INavigationService navigation,
    ILocalizationService localization)
{
    /// <summary>Asks first whether UniFit should make a suggestion or stay out of the way.</summary>
    public async Task CreateAsync()
    {
        var (suggestion, own) = (localization["PlanFlow_Suggestion"], localization["PlanFlow_Own"]);
        var choice = await dialogs.ShowActionSheetAsync(localization["PlanFlow_Title"], localization["Common_Cancel"], [suggestion, own]);
        if (choice == suggestion)
        {
            await SuggestAsync();
        }
        else if (choice == own)
        {
            editor.StartEmpty();
            await OpenAsync(Routes.PlanEditor);
        }
    }

    public Task SuggestAsync() => OpenAsync(Routes.NewPlan);

    public async Task StartAsync(TrainingPlan plan)
    {
        if (await MayEndAsync("Plan_SwitchTitle") && await WithGoalsAsync(plan) is { } id)
        {
            await StartAsync(id);
        }
    }

    /// <summary>Saves the suggestion and starts it. It already knows the goals.</summary>
    public async Task StartDraftAsync()
    {
        if (await MayEndAsync("Plan_SwitchTitle"))
        {
            await StartAsync(await editor.SaveDraftAsync());
        }
    }

    public async Task EndAsync()
    {
        if (await MayEndAsync("Plan_EndTitle"))
        {
            await plans.DeactivateAsync();
        }
    }

    /// <summary>Adds the goals that the running plan leaves out. The progress stays.</summary>
    public async Task TakeGoalsAsync()
    {
        if (await plans.GetActiveAsync() is { } active && await MissingAsync(active.Plan) is { Count: > 0 } missing)
        {
            await plans.ContinueWithAsync(await editor.SaveWithGoalsAsync(active.Plan.Id, missing));
        }
    }

    // Everything about plans happens in their tab. Otherwise a finished editor would stay open behind another tab.
    private async Task OpenAsync(string route)
    {
        await navigation.ShellNavigationTo(Routes.PlansRoot);
        await navigation.GoToAsync(route);
    }

    private async Task StartAsync(string planId)
    {
        await plans.ActivateAsync(planId);
        tutorial.Report(GuidanceEvents.PlanStarted);
        await navigation.ShellNavigationTo(Routes.PlansRoot);
        await navigation.ShellNavigationTo(Routes.TodayRoot);
    }

    private async Task<bool> MayEndAsync(string title)
    {
        if (await plans.GetActiveAsync() is not { IsCompleted: false, State.CompletedWorkouts: > 0 } active)
        {
            return true;
        }

        var name = localization.Pick(active.Plan.Name) ?? active.Plan.Id;
        return await dialogs.ConfirmAsync(
            localization[title],
            localization.Format("Plan_EndText", name, active.State.CompletedWorkouts, active.Total),
            localization["Plan_EndConfirm"],
            localization["Common_Cancel"]);
    }

    /// <summary>Whoever put a plan together has decided about the goals. A ready-made one does not know them.</summary>
    /// <returns>The plan to start, or null when the user changed their mind.</returns>
    private async Task<string?> WithGoalsAsync(TrainingPlan plan)
    {
        if (plans.IsUserPlan(plan.Id) || await MissingAsync(plan) is not { Count: > 0 } missing)
        {
            return plan.Id;
        }

        var (take, pause) = (localization["PlanFlow_TakeGoals"], localization["PlanFlow_PauseGoals"]);
        var names = string.Join(", ", missing.Select(exercises.NameOf));
        var choice = await dialogs.ShowActionSheetAsync(localization.Format("PlanFlow_Goals", names), localization["Common_Cancel"], [take, pause]);
        return choice == take ? await editor.SaveWithGoalsAsync(plan.Id, missing) : choice == pause ? plan.Id : null;
    }

    private async Task<List<string>> MissingAsync(TrainingPlan plan) =>
        (await goals.GetAllAsync()).Select(day => day.Goal).Where(goal => goal.ReachedDay is null && !goal.IsIn(plan)).Select(goal => goal.ExerciseId).Distinct().ToList();
}
