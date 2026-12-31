using System.Text;
using UniFit.Data.Backup;
using UniFit.Data.Content;
using UniFit.Data.Repository;
using UniFit.Models;
using UniFit.Models.Equipment;
using UniFit.Models.Exercises;
using UniFit.Models.Goals;
using UniFit.Models.Plans;
using UniFit.Models.Profile;
using UniFit.Models.Reminders;
using UniFit.Models.Training;
using UniFit.Services.Backup;
using UniFit.Services.Localization;
using UniFit.Services.Reminders;
using UniFit.Services.Settings;
using UniFit.Services.Support;
using UniFit.Services.Training;
using Xunit;

namespace UniFit.Tests;

public sealed class BackupTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("unifit-backup").FullName;
    private readonly FakeFiles files = new();
    private readonly FakeReminders reminders = new();

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task Everything_arrives_on_another_device()
    {
        using var old = Open("old");
        var workout = new WorkoutRecord { Day = 740000, Effort = Effort.Hard, ReachedGoal = true, Sets = [new SetRecord { ExerciseId = "squat", Unit = MeasureUnit.Reps, Done = 12, Kilograms = 7.5 }] };
        var plan = new UserPlan { Plan = new TrainingPlan { Id = "user-1", DaysPerWeek = 2, Name = { ["any"] = "Übung \"A\"" }, Workouts = [new PlanWorkout { Items = [new PlanItem { ExerciseId = "situp", Amount = 9 }] }] } };
        await old.SaveAsync(workout);
        await old.SaveAsync(plan);
        await old.SaveAsync(new Goal { ExerciseId = "situp", TrainingExerciseId = "situp", Target = 50, EstimatedMax = 12.5, Pace = GoalPace.Fast });
        await old.SaveAsync(new ActivePlan { PlanId = "user-1", CompletedWorkouts = 3 });
        await old.SaveAsync(new UserProfile { BirthYear = 1990, HeightCm = 180.5 });
        await old.SaveAsync(new WeightEntry { Day = 740000, Kilograms = 81.3 });
        await old.SaveAsync(new EquipmentItem { Type = EquipmentType.Kettlebell, Kilograms = 16, Count = 2 });
        await old.SaveAsync(new Reminder { Hour = 7, Minute = 30, Days = [DayOfWeek.Monday, DayOfWeek.Friday], UsesDayTimes = true, DayTimes = [new DayTime { Day = DayOfWeek.Friday, Hour = 9 }] });
        var supported = new SupportMemory(new FakePreferences(), new FakeTime());
        supported.Add(new SupportPurchase(SupportProduct.All[0], null, "1"));
        Assert.True(await Service(old, new FakeSettings { Language = "de", VoiceCues = true, OnlineAccess = true, Figure = FigureStyle.Female }, supported).ExportAsync());
        Assert.Equal("UniFit-2026-01-05-1200.json", files.Name);

        using var fresh = Open("fresh");
        await fresh.SaveAsync(new Goal { ExerciseId = "squat", TrainingExerciseId = "squat", Target = 1 });
        var settings = new FakeSettings();
        var support = new SupportMemory(new FakePreferences(), new FakeTime());
        var service = Service(fresh, settings, support);
        var backup = await service.OpenAsync();
        await service.RestoreAsync(backup!);

        var record = Assert.Single(await fresh.GetAllAsync<WorkoutRecord>());
        Assert.Equal((workout.Id, 740000, Effort.Hard, true), (record.Id, record.Day, record.Effort, record.ReachedGoal));
        var set = Assert.Single(record.Sets);
        Assert.Equal(("squat", 12, 7.5), (set.ExerciseId, set.Done, set.Kilograms));
        var goal = Assert.Single(await fresh.GetAllAsync<Goal>());
        Assert.Equal((50, 12.5, GoalPace.Fast), (goal.Target, goal.EstimatedMax, goal.Pace));
        Assert.Equal("Übung \"A\"", (await fresh.FindAsync<UserPlan>(plan.Id))!.Plan.Name["any"]);
        Assert.Equal(3, Assert.Single(await fresh.GetAllAsync<ActivePlan>()).CompletedWorkouts);
        Assert.Equal(180.5, (await fresh.FindAsync<UserProfile>(UserProfile.SingleId))!.HeightCm);
        Assert.Equal(81.3, Assert.Single(await fresh.GetAllAsync<WeightEntry>()).Kilograms);
        Assert.Equal(EquipmentType.Kettlebell, Assert.Single(await fresh.GetAllAsync<EquipmentItem>()).Type);
        var reminder = Assert.Single(await fresh.GetAllAsync<Reminder>());
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Friday], reminder.Days);
        Assert.Equal((new TimeSpan(7, 30, 0), new TimeSpan(9, 0, 0)), (reminder.TimeOn(DayOfWeek.Monday), reminder.TimeOn(DayOfWeek.Friday)));
        Assert.Equal(("de", true, FigureStyle.Female), (settings.Language, settings.VoiceCues, settings.Figure));
        Assert.False(settings.OnlineAccess);
        Assert.True(support.IsSupporter);
        Assert.Equal(1, reminders.Refreshed);
    }

    /// <summary>Whoever adds something to the database has to add it to the backup as well.</summary>
    [Fact]
    public void No_kind_of_data_is_forgotten()
    {
        var stored = typeof(IEntity).Assembly.GetTypes().Where(type => type is { IsClass: true } && type.IsAssignableTo(typeof(IEntity)));
        var saved = typeof(BackupContent).GetProperties()
            .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(List<>))
            .Select(property => property.PropertyType.GetGenericArguments()[0]);
        Assert.Equal(stored.Select(type => type.Name).Order(), saved.Select(type => type.Name).Order());
    }

    [Theory]
    [InlineData("", BackupProblem.Unreadable)]
    [InlineData("not json", BackupProblem.Unreadable)]
    [InlineData("null", BackupProblem.Unreadable)]
    [InlineData("""{ "name": "another file" }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "Other", "format": 1 }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 2 }""", BackupProblem.TooNew)]
    [InlineData("""{ "app": "UniFit", "format": 1, "goals": null }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1, "goals": [null] }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1, "workouts": [{ "sets": null }] }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1, "weights": [{ "day": -5 }] }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1, "plans": [{ "plan": { "daysPerWeek": 0 } }] }""", BackupProblem.Unreadable)]
    [InlineData("""{ "app": "UniFit", "format": 1, "workouts": [{ "sets": [{ "exerciseId": "from-the-future" }] }] }""", BackupProblem.TooNew)]
    public async Task Unusable_files_are_refused(string json, BackupProblem problem)
    {
        files.Content = Encoding.UTF8.GetBytes(json);
        var error = await Assert.ThrowsAsync<BackupException>(() => Service(new MemoryRepository(), new FakeSettings()).OpenAsync());
        Assert.Equal(problem, error.Problem);
    }

    [Fact]
    public async Task Cancelling_the_dialogs_changes_nothing()
    {
        files.IsCancelled = true;
        var service = Service(new MemoryRepository(), new FakeSettings());
        Assert.False(await service.ExportAsync());
        Assert.Null(await service.OpenAsync());
    }

    [Fact]
    public async Task A_failed_restore_keeps_the_old_data()
    {
        using var repository = Open("kept");
        var goal = new Goal { ExerciseId = "situp", Target = 50 };
        await repository.SaveAsync(goal);

        await Assert.ThrowsAnyAsync<Exception>(() => repository.ReplaceAllAsync([new Goal { Target = 1 }, null!]));

        Assert.Equal(goal.Id, Assert.Single(await repository.GetAllAsync<Goal>()).Id);
        await repository.ReplaceAllAsync([]);
        Assert.Empty(await repository.GetAllAsync<Goal>());
    }

    private LiteDbRepository Open(string name) => new(Path.Combine(folder, $"{name}.db"));

    private BackupService Service(IRepository repository, FakeSettings settings, SupportMemory? support = null)
    {
        var time = new FakeTime();
        support ??= new SupportMemory(new FakePreferences(), time);
        return new BackupService(repository, files, new BackupCheck(new ContentCatalog()), new SettingsTransfer(settings, new LocalizationService(settings)), support, new WorkoutRunner(new FakeTicker(), time, new SilentCues()), new FakeScheduler(), reminders, time);
    }

    private sealed class FakeFiles : IBackupFiles
    {
        public string? Name { get; private set; }
        public byte[] Content { get; set; } = [];
        public bool IsCancelled { get; set; }

        public Task<bool> SaveAsync(string fileName, byte[] content)
        {
            (Name, Content) = (fileName, content);
            return Task.FromResult(!IsCancelled);
        }

        public Task<Stream?> OpenAsync() => Task.FromResult<Stream?>(IsCancelled ? null : new MemoryStream(Content));
    }

    private sealed class FakeScheduler : INotificationScheduler
    {
        public Task<bool> RequestPermissionAsync() => Task.FromResult(true);
        public Task ReplaceAllAsync(IReadOnlyList<ScheduledNotification> notifications) => Task.CompletedTask;
    }

    private sealed class FakeReminders : IReminderService
    {
        public int Refreshed { get; private set; }
        public Task<IReadOnlyList<Reminder>> GetAllAsync() => throw new NotSupportedException();
        public Task<Reminder?> AddAsync() => throw new NotSupportedException();
        public Task<bool> SaveAsync(Reminder reminder) => throw new NotSupportedException();
        public Task DeleteAsync(Guid id) => throw new NotSupportedException();

        public Task RefreshAsync()
        {
            Refreshed++;
            return Task.CompletedTask;
        }
    }
}
