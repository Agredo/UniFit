using UniFit.Data.Content;
using UniFit.Models.Exercises;
using Xunit;

namespace UniFit.Tests;

public class ContentTests
{
    private static readonly string[] Languages = ["de", "en"];
    private readonly ContentCatalog content = new();

    [Fact]
    public void Every_exercise_is_complete_in_every_language()
    {
        foreach (var exercise in content.Exercises)
        {
            foreach (var language in Languages)
            {
                Assert.False(string.IsNullOrWhiteSpace(exercise.Name[language]), exercise.Id);
                Assert.False(string.IsNullOrWhiteSpace(exercise.Summary[language]), exercise.Id);
                Assert.False(string.IsNullOrWhiteSpace(exercise.Mistake[language]), exercise.Id);
                Assert.Equal(3, exercise.Steps[language].Length);
            }
        }
    }

    [Fact]
    public void Every_exercise_has_an_animation() =>
        Assert.All(content.Exercises, exercise => Assert.NotNull(content.Find(exercise.Id)));

    [Fact]
    public void Every_reference_points_to_something_that_exists()
    {
        var exercises = content.Exercises.Select(e => e.Id).ToHashSet();
        var sources = content.Sources.Select(s => s.Id).ToHashSet();

        Assert.All(content.Exercises, exercise =>
        {
            Assert.True(exercise.Easier is null || exercises.Contains(exercise.Easier), exercise.Id);
            Assert.True(exercise.Harder is null || exercises.Contains(exercise.Harder), exercise.Id);
            Assert.All(exercise.Sources, source => Assert.Contains(source, sources));
        });
        Assert.All(content.Plans.SelectMany(p => p.Workouts).SelectMany(w => w.Items), item => Assert.Contains(item.ExerciseId, exercises));
    }

    [Fact]
    public void Chains_of_easier_variations_end()
    {
        foreach (var exercise in content.Exercises)
        {
            var seen = new HashSet<string>();
            for (Exercise? current = exercise; current is not null; current = content.Exercises.FirstOrDefault(e => e.Id == current.Easier))
            {
                Assert.True(seen.Add(current.Id), $"{exercise.Id} runs in a circle.");
            }
        }
    }
}
