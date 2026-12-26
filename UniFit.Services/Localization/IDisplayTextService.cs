using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;

namespace UniFit.Services.Localization;

/// <summary>Turns domain values into the texts the pages show.</summary>
public interface IDisplayTextService
{
    string Amount(int amount, MeasureUnit unit);
    string Muscles(IEnumerable<Muscle> muscles);
    string Category(ExerciseCategory category);
    string Category(PlanCategory category);
    string Level(int level);
    string DayTitle(DayKind kind);
    string DayHint(DayKind kind);
    string Prescription(Prescription prescription);
    string Forecast(GoalForecast forecast);
    string Clock(int seconds);
}
