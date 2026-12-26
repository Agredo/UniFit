using UniFit.Data.Repository;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Training;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public class StorageTests
{
    [Fact]
    public async Task LiteDb_stores_updates_and_deletes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"unifit-{Guid.NewGuid():N}.db");
        try
        {
            var goal = new Goal { ExerciseId = "situp", Target = 50, EstimatedMax = 12.5, Pace = GoalPace.Fast };
            using (var repository = new LiteDbRepository(path))
            {
                await repository.SaveAsync(goal);
                goal.Target = 60;
                await repository.SaveAsync(goal);
            }

            using (var repository = new LiteDbRepository(path))
            {
                var loaded = Assert.Single(await repository.GetAllAsync<Goal>());
                Assert.Equal((goal.Id, 60, 12.5, GoalPace.Fast), (loaded.Id, loaded.Target, loaded.EstimatedMax, loaded.Pace));
                await repository.DeleteAsync<Goal>(goal.Id);
                Assert.Null(await repository.FindAsync<Goal>(goal.Id));
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task Streak_survives_an_untrained_today()
    {
        var time = new FakeTime();
        var log = new WorkoutLogService(new MemoryRepository(), time);
        var today = DateOnly.FromDateTime(time.Now.Date).DayNumber;
        foreach (var day in new[] { today - 1, today - 2, today - 3, today - 7 })
        {
            await log.AddAsync(new WorkoutRecord { Day = day, DurationSeconds = 60, Sets = [new SetRecord { ExerciseId = "squat", Unit = MeasureUnit.Reps, Done = 10 }] });
        }

        var stats = await log.GetStatsAsync(2);
        Assert.Equal(3, stats.CurrentStreak);
        Assert.Equal(3, stats.BestStreak);
        Assert.Equal(4, stats.TotalWorkouts);
        Assert.Equal(new[] { 4, 0 }, stats.WorkoutsPerWeek);
    }
}
