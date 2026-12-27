using UniFit.Models.Exercises;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;

namespace UniFit.Services.Presentation;

public sealed class GuidePresenter(
    IExerciseService exercises,
    ICatalogPresenter catalog,
    IDisplayTextService texts,
    ILocalizationService localization) : IGuidePresenter
{
    private const string Bullet = "•";

    public IReadOnlyList<GuideSection> Guide(string exerciseId)
    {
        var exercise = exercises.Get(exerciseId);
        var guide = exercises.GuideOf(exercise);
        var muscles = texts.Muscles(exercise.PrimaryMuscles.Count > 0 ? exercise.PrimaryMuscles : exercise.SecondaryMuscles);
        return
        [
            Section(GuidePart.Overview, [localization.Pick(exercise.Summary), localization.Format("Guide_Trains", muscles)]),
            new GuideSection(GuidePart.Steps, Title(GuidePart.Steps), (localization.Pick(exercise.Steps) ?? [])
                .Select((step, index) => new GuideLine((index + 1).ToString(localization.Culture), step)).ToList()),
            Section(GuidePart.Breathing, [localization[$"Breathing_{BreathingOf(exercise)}"]]),
            Section(GuidePart.Mistakes, [localization.Pick(exercise.Mistake), .. localization.Pick(guide.Mistakes) ?? []]),
            Section(GuidePart.Beginner, [localization.Pick(guide.Beginner)]),
            Section(GuidePart.Advanced, [localization.Pick(guide.Advanced)]),
            new GuideSection(GuidePart.Science, Title(GuidePart.Science), exercises.FactsOf(exercise)
                .Select(fact => new GuideLine(Bullet, localization.Pick(fact.Text) ?? string.Empty, catalog.Source(fact.SourceId))).ToList()),
        ];
    }

    public SourceDetail Source(string sourceId) => new(
        catalog.Source(sourceId),
        exercises.AllFacts.Where(fact => fact.SourceId == sourceId).Select(fact => localization.Pick(fact.Text) ?? string.Empty).ToList(),
        exercises.All.Where(exercise => exercises.SourcesOf(exercise).Any(source => source.Id == sourceId))
            .Select(exercise => catalog.Exercise(exercise.Id).Card).ToList());

    private GuideSection Section(GuidePart part, IReadOnlyList<string?> lines) =>
        new(part, Title(part), lines.OfType<string>().Select(line => new GuideLine(lines.Count > 1 && part != GuidePart.Overview ? Bullet : string.Empty, line)).ToList());

    private string Title(GuidePart part) => localization[$"Guide_{part}"];

    private static string BreathingOf(Exercise exercise) => exercise.Category switch
    {
        ExerciseCategory.Yoga => "Calm",
        ExerciseCategory.Cardio => "Rhythm",
        _ => exercise.Measure == MeasureUnit.Seconds ? "Hold" : "Effort",
    };
}
