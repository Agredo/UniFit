using UniFit.Data.Content;
using UniFit.Services.Exercises;
using UniFit.Services.Feedback;
using UniFit.Services.Localization;
using UniFit.Services.Plans;
using UniFit.Services.Profile;
using UniFit.Services.Equipment;
using UniFit.Services.Presentation;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class GuideTests
{
    private readonly ContentCatalog content = new();
    private readonly FakeSettings settings = new();
    private readonly FakeSpeech speech = new();
    private readonly LocalizationService localization;
    private readonly GuidePresenter guides;
    private readonly GuideReader reader;

    public GuideTests()
    {
        localization = new LocalizationService(settings);
        var exercises = new ExerciseService(content, localization);
        var workouts = new WorkoutFactory(exercises, localization);
        var repository = new MemoryRepository();
        var texts = new DisplayTextService(localization);
        var time = new FakeTime();
        var plans = new PlanService(content, repository, workouts, time);
        var analyzer = new PlanAnalyzer(exercises, workouts, plans, new ProfileService(repository, time));
        var catalog = new CatalogPresenter(exercises, plans, workouts, new EquipmentService(repository), analyzer, texts, localization, time);
        guides = new GuidePresenter(exercises, catalog, texts, localization);
        reader = new GuideReader(speech, settings);
    }

    [Fact]
    public void Every_exercise_is_explained_in_every_language()
    {
        Assert.Equal(content.Exercises.Select(e => e.Id).Order(), content.Guides.Select(g => g.Id).Order());
        foreach (var language in localization.SupportedLanguages)
        {
            localization.SetLanguage(language);
            foreach (var exercise in content.Exercises)
            {
                var sections = guides.Guide(exercise.Id);
                Assert.Equal(Enum.GetValues<GuidePart>(), sections.Select(section => section.Part));
                Assert.All(sections.SelectMany(section => section.Spoken), text => Assert.True(text.Length > 3 && !text.Contains('_'), $"{exercise.Id}: {text}"));
                Assert.Equal(3, sections.Single(section => section.Part == GuidePart.Mistakes).Lines.Count);
            }
        }
    }

    [Fact]
    public void Every_finding_names_its_study()
    {
        var sources = content.Sources.Select(source => source.Id).ToHashSet();
        Assert.Equal(sources.Count, content.Sources.Count);
        Assert.All(content.Facts, fact => Assert.Contains(fact.SourceId, sources));
        Assert.All(content.Exercises, exercise => Assert.All(
            guides.Guide(exercise.Id).Single(section => section.Part == GuidePart.Science).Lines, line => Assert.NotNull(line.Source)));
        Assert.All(content.Sources, source => Assert.Equal(source.Url, guides.Source(source.Id).Card.Url));
        Assert.Contains(guides.Source("kubo2019").Exercises, exercise => exercise.Id == "squat");
    }

    [Fact]
    public void Reading_goes_through_all_sections()
    {
        reader.Open("squat", [["a", "b"], ["c"]]);
        Assert.False(reader.IsReading); // Only by itself when that is switched on.

        reader.Read();
        Assert.Equal((true, 0), (reader.IsReading, reader.Section));
        speech.Finish();
        speech.Finish();
        Assert.Equal(1, reader.Section);
        speech.Finish();
        Assert.Equal((false, -1), (reader.IsReading, reader.Section));
        Assert.Equal(new[] { "a", "b", "c" }, speech.Texts);
    }

    [Fact]
    public void Stopping_ends_the_speech_and_another_section_can_be_chosen()
    {
        reader.Open("squat", [["a"], ["b"], ["c"]]);
        reader.Read();
        reader.Read(from: 2);
        Assert.Equal((true, 2), (reader.IsReading, reader.Section));
        reader.Stop();
        Assert.Equal((false, -1, false), (reader.IsReading, reader.Section, reader.HasFailed));
        Assert.Equal(new[] { "a", "c" }, speech.Texts);
    }

    [Fact]
    public void Automatic_reading_starts_once_per_exercise()
    {
        reader.IsAutomatic = true;
        reader.Open("squat", [["a"]]);
        Assert.True(reader.IsReading);
        reader.Stop();
        reader.Open("squat", [["a"]]); // Back from another page.
        Assert.False(reader.IsReading);
        reader.Open("pushup", [["b"]]);
        Assert.Equal(new[] { "a", "b" }, speech.Texts);
    }

    [Fact]
    public void A_device_without_a_voice_is_reported()
    {
        speech.IsBroken = true;
        reader.Open("squat", [["a"]]);
        reader.Read();
        Assert.Equal((false, true), (reader.IsReading, reader.HasFailed));
    }

    private sealed class FakeSpeech : ISpeechOutput
    {
        private TaskCompletionSource? current;

        public bool IsBroken { get; set; }

        public List<string> Texts { get; } = [];

        public Task SpeakAsync(string text, CancellationToken cancellation = default)
        {
            if (IsBroken)
            {
                throw new InvalidOperationException("No voice.");
            }

            Texts.Add(text);
            var speaking = current = new TaskCompletionSource();
            cancellation.Register(() => speaking.TrySetCanceled(cancellation));
            return speaking.Task;
        }

        public void Finish() => current!.TrySetResult();
    }
}
