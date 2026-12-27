using AgredoApplication.Tutorial;
using UniFit.Services.Localization;

namespace UniFit.Services.Guidance;

/// <summary>The tour of the start page, the tips and the first steps.</summary>
public static class UniFitTutorials
{
    public const string TodayTour = "today";
    public const string FirstSteps = "first-steps";

    private const int WorkoutsBeforeOwnPlan = 3;

    public static TutorialPlan Create(ILocalizationService localization)
    {
        TutorialText Text(string key) => new(() => localization[key]);

        return new TutorialPlan
        {
            Tours =
            [
                new Tour(
                    TodayTour,
                    new TourStep("week") { Target = GuidanceTargets.Week, Title = Text("Tour_WeekTitle"), Text = Text("Tour_WeekText") },
                    new TourStep("plan")
                    {
                        Target = GuidanceTargets.Plan,
                        Title = Text("Tour_PlanTitle"),
                        Text = Text("Tour_PlanText"),
                        ShowWhen = When.Happened(GuidanceEvents.PlanStarted),
                    },
                    new TourStep("goal") { Target = GuidanceTargets.AddGoal, Title = Text("Tour_GoalTitle"), Text = Text("Tour_GoalText") },
                    new TourStep("menu") { Title = Text("Tour_MenuTitle"), Text = Text("Tour_MenuText") })
                {
                    StartWhen = When.Happened(GuidanceEvents.WelcomeDone),
                },
            ],
            Tips =
            [
                new Tip("read")
                {
                    Target = GuidanceTargets.Read,
                    Title = Text("Tip_ReadTitle"),
                    Text = Text("Tip_ReadText"),
                    ShowWhen = When.Happened(GuidanceEvents.ExerciseOpened) & When.Never(GuidanceEvents.ExerciseRead),
                },
                new Tip("own-plan")
                {
                    Target = GuidanceTargets.CreatePlan,
                    Title = Text("Tip_OwnPlanTitle"),
                    Text = Text("Tip_OwnPlanText"),
                    ShowWhen = When.Happened(GuidanceEvents.WorkoutFinished, WorkoutsBeforeOwnPlan),
                },
            ],
            Checklists =
            [
                new Checklist(
                    FirstSteps,
                    new ChecklistItem("choose", When.Happened(GuidanceEvents.PlanStarted) | When.Happened(GuidanceEvents.GoalAdded)) { Title = Text("Steps_Choose"), Route = "//plans" },
                    new ChecklistItem("weights", When.Happened(GuidanceEvents.WeightsEntered))
                    {
                        Title = Text("Steps_Weights"),
                        Route = "//equipment",
                        ShowWhen = When.Happened(GuidanceEvents.WeightsOwned),
                    },
                    new ChecklistItem("exercise", When.Happened(GuidanceEvents.ExerciseOpened)) { Title = Text("Steps_Exercise"), Route = "//exercises" },
                    new ChecklistItem("workout", When.Happened(GuidanceEvents.WorkoutFinished)) { Title = Text("Steps_Workout") })
                {
                    Title = Text("Steps_Title"),
                    DoneText = Text("Steps_Done"),
                    ShowWhen = When.Happened(GuidanceEvents.WelcomeDone) | When.Happened(GuidanceEvents.WelcomeSkipped),
                },
            ],
        };
    }
}
