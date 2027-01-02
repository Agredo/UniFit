using AgredoApplication.Onboarding;
using AgredoApplication.Tutorial;
using AgredoApplication.WhatsNew;
using UniFit.Models.Equipment;
using UniFit.Services.Equipment;
using UniFit.Services.Goals;
using UniFit.Services.Plans;
using UniFit.Services.Profile;
using UniFit.Services.Training;

namespace UniFit.Services.Guidance;

public sealed class WelcomeService(
    WelcomeFlow welcome,
    IOnboardingPresenter presenter,
    IOnboardingService onboarding,
    ITutorialEngine tutorial,
    IWhatsNewService whatsNew,
    IPlanService plans,
    IGoalService goals,
    IWorkoutLogService log,
    IProfileService profiles,
    IEquipmentService equipment) : IWelcomeService
{
    private bool isOpen;

    public async Task ShowIfDueAsync()
    {
        if (isOpen || !await onboarding.IsDueAsync(welcome.Flow))
        {
            return;
        }

        if (await IsInUseAsync())
        {
            await onboarding.MarkAsSeenAsync(welcome.Flow);
            return;
        }

        // For new users everything is new. This comes first: the page below appears again while the answers
        // are still being applied, and it would show the release notes right away.
        await whatsNew.MarkAsSeenAsync();
        await ShowAsync(isRepeated: false);
    }

    public Task ShowAgainAsync()
    {
        tutorial.Reset(withEvents: true);
        return ShowAsync(isRepeated: true);
    }

    private async Task ShowAsync(bool isRepeated)
    {
        // The page below appears again while the answers are still being applied.
        isOpen = true;
        try
        {
            var result = await presenter.ShowAsync(welcome.Flow, isRepeated);
            if (result.IsCompleted)
            {
                await ApplyAsync(result.Answers);
            }

            tutorial.Report(result.IsCompleted ? GuidanceEvents.WelcomeDone : GuidanceEvents.WelcomeSkipped);
        }
        finally
        {
            isOpen = false;
        }
    }

    private async Task ApplyAsync(OnboardingAnswers answers)
    {
        if (answers.GetNumber(WelcomeFlow.DaysStep) is { } days)
        {
            var profile = await profiles.GetAsync();
            profile.WeeklyTarget = days;
            await profiles.SaveAsync(profile, weightKg: null);
        }

        if (WelcomeFlow.EquipmentOf(answers) is { } chosen)
        {
            foreach (var type in new[] { EquipmentType.Bench, EquipmentType.Rack, EquipmentType.PullUpBar })
            {
                await equipment.SetAvailableAsync(type, chosen.Contains(type));
            }

            if (chosen.Overlaps([EquipmentType.Dumbbell, EquipmentType.Kettlebell, EquipmentType.Barbell]))
            {
                tutorial.Report(GuidanceEvents.WeightsOwned);
            }
        }

        if (answers.Get(WelcomeFlow.PlanStep) is { } plan && plan != WelcomeFlow.NoPlan)
        {
            await plans.ActivateAsync(plan);
            tutorial.Report(GuidanceEvents.PlanStarted);
        }
    }

    private async Task<bool> IsInUseAsync() =>
        (await log.GetAllAsync()).Count > 0 || (await goals.GetAllAsync()).Count > 0 || await plans.GetActiveAsync() is not null;
}
