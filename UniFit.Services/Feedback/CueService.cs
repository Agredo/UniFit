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
    public void StepStarted(WorkoutStep step) =>
        Speak(step.IsOpenEnded
            ? $"{exercises.NameOf(step.ExerciseId)}. {localization["Prescription_Test"]}"
            : $"{exercises.NameOf(step.ExerciseId)}. {texts.AmountWithWeight(step.Amount, step.Unit, step.Kilograms, exercises.Get(step.ExerciseId).Load)}");

    public void CountdownTick() => Vibrate(strong: false);

    public void SetFinished() => Vibrate(strong: true);

    public void WorkoutFinished()
    {
        Vibrate(strong: true);
        Speak(localization["Workout_Finished"]);
    }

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

    private void Speak(string text)
    {
        if (settings.VoiceCues)
        {
            _ = SpeakAsync(text);
        }
    }

    private async Task SpeakAsync(string text)
    {
        try
        {
            await speech.SpeakAsync(text);
        }
        catch (Exception)
        {
            // Same as above: speech output is optional.
        }
    }
}
