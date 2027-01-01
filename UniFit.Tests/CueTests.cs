using AgredoApplication.MVVM.Services.Abstractions.Application;
using UniFit.Data.Content;
using UniFit.Models.Exercises;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Feedback;
using UniFit.Services.Localization;
using Xunit;

namespace UniFit.Tests;

public class CueTests
{
    private readonly FakeSettings settings = new() { VoiceCues = true };
    private readonly Voice voice = new();
    private readonly CueService cues;

    public CueTests()
    {
        var localization = new LocalizationService(settings);
        cues = new CueService(new NoHaptics(), voice, settings, new ExerciseService(new ContentCatalog(), localization), new DisplayTextService(localization), localization);
    }

    [Fact]
    public void The_common_mistake_is_read_once_per_exercise()
    {
        cues.StepStarted(Row(set: 1, side: 1), isAnnounced: false);
        Assert.Contains("Common mistake", voice.Last);
        Assert.Contains("First side", voice.Last);

        // In a break it comes before the set, so the set itself stays short.
        cues.RestStarted(Row(set: 1, side: 1));
        Assert.Contains("Common mistake", voice.Last);
        cues.StepStarted(Row(set: 1, side: 1), isAnnounced: true);
        Assert.DoesNotContain("Common mistake", voice.Last);

        cues.RestStarted(Row(set: 2, side: 1));
        Assert.DoesNotContain("Common mistake", voice.Last);
    }

    [Fact]
    public void The_second_side_is_announced()
    {
        cues.RestStarted(Row(set: 1, side: 2));
        Assert.Equal("Change sides.", voice.Last);
        cues.StepStarted(Row(set: 1, side: 2), isAnnounced: true);
        Assert.StartsWith("Now the other side.", voice.Last);
    }

    [Fact]
    public void Mistakes_and_the_voice_can_be_switched_off()
    {
        settings.ReadMistakes = false;
        cues.StepStarted(Row(set: 1, side: 1), isAnnounced: false);
        Assert.DoesNotContain("Common mistake", voice.Last);

        settings.VoiceCues = false;
        voice.Last = string.Empty;
        cues.StepStarted(Row(set: 1, side: 1), isAnnounced: false);
        Assert.Empty(voice.Last);
    }

    [Fact]
    public void A_new_announcement_ends_the_old_one()
    {
        cues.RestStarted(Row(set: 1, side: 1));
        var old = voice.Cancellation;
        cues.StepStarted(Row(set: 1, side: 1), isAnnounced: true);
        Assert.True(old.IsCancellationRequested);
        cues.Stop();
        Assert.True(voice.Cancellation.IsCancellationRequested);
    }

    private static WorkoutStep Row(int set, int side) => new("one-arm-row", MeasureUnit.Reps, 10, 60, set, 3, side);

    private sealed class Voice : ISpeechOutput
    {
        public string Last { get; set; } = string.Empty;

        public CancellationToken Cancellation { get; private set; }

        public Task SpeakAsync(string text, CancellationToken cancellation = default)
        {
            (Last, Cancellation) = (text, cancellation);
            return Task.CompletedTask;
        }
    }

    private sealed class NoHaptics : IHapticFeedback
    {
        public void PerformClick() { }
        public void PerformLongPress() { }
    }
}
