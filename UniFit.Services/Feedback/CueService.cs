using AgredoApplication.MVVM.Services.Abstractions.Application;
using UniFit.Models.Training;
using UniFit.Services.Exercises;
using UniFit.Services.Localization;
using UniFit.Services.Settings;

namespace UniFit.Services.Feedback;

public sealed class CueService(
    IHapticFeedback haptics,
    ISpeechOutput speech,
    IAppSettings settings,
    IExerciseService exercises,
    IDisplayTextService texts,
    ILocalizationService localization) : ICueService
{
    private const int SecondSide = 2;

    private CancellationTokenSource? speaking;

    public void StepStarted(WorkoutStep step, bool isAnnounced)
    {
        var amount = step.IsOpenEnded
            ? localization["Prescription_Test"]
            : texts.AmountWithWeight(step.Amount, step.Unit, step.Kilograms, exercises.Get(step.ExerciseId).Load);
        Speak(
            step.Side == SecondSide ? localization["Cue_OtherSide"] : exercises.NameOf(step.ExerciseId),
            amount,
            step.Side == 1 ? localization["Cue_FirstSide"] : null,
            isAnnounced ? null : MistakeOf(step));
    }

    public void RestStarted(WorkoutStep next)
    {
        if (next.Side == SecondSide)
        {
            Speak(localization["Cue_ChangeSide"]);
            return;
        }

        Speak(localization.Format("Cue_Next", exercises.NameOf(next.ExerciseId)), MistakeOf(next));
    }

    public void CountdownTick() => Vibrate(strong: false);

    public void SetFinished() => Vibrate(strong: true);

    public void WorkoutFinished()
    {
        Vibrate(strong: true);
        Speak(localization["Workout_Finished"]);
    }

    public void Stop() => speaking?.Cancel();

    /// <summary>Once per exercise is enough to remember it.</summary>
    private string? MistakeOf(WorkoutStep step) =>
        settings.ReadMistakes && step is { SetNumber: 1, Side: not SecondSide } && localization.Pick(exercises.Get(step.ExerciseId).Mistake) is { } mistake
            ? localization.Format("Workout_Mistake", mistake)
            : null;

    private void Vibrate(bool strong)
    {
        if (!settings.Haptics)
        {
            return;
        }

        try
        {
            if (strong)
            {
                haptics.PerformLongPress();
            }
            else
            {
                haptics.PerformClick();
            }
        }
        catch (Exception)
        {
            // Not every device can vibrate. A missing cue must never stop a workout.
        }
    }

    private void Speak(params string?[] sentences)
    {
        // The newest announcement counts, also when the break was skipped in the middle of a sentence.
        speaking?.Cancel();
        if (settings.VoiceCues)
        {
            speaking = new CancellationTokenSource();
            _ = SpeakAsync(string.Join(' ', sentences.OfType<string>().Select(Sentence)), speaking.Token);
        }
    }

    private static string Sentence(string text) => text.Length > 0 && char.IsPunctuation(text[^1]) ? text : $"{text}.";

    private async Task SpeakAsync(string text, CancellationToken cancellation)
    {
        try
        {
            await speech.SpeakAsync(text, cancellation);
        }
        catch (Exception)
        {
            // Same as above: speech output is optional.
        }
    }
}
