using System.Text.Json;
using UniFit.Data.Backup;
using UniFit.Data.Sharing;
using UniFit.Models.Equipment;
using UniFit.Models.Plans;
using UniFit.Services.Backup;
using UniFit.Services.Equipment;
using UniFit.Services.Localization;
using UniFit.Services.Plans;

namespace UniFit.Services.Sharing;

public sealed class SharingService(
    IPlanService plans,
    IEquipmentService equipment,
    IBackupFiles files,
    IShareSheet sheet,
    BackupCheck check,
    ILocalizationService localization) : ISharingService
{
    private const int MaximumBytes = 4 * 1024 * 1024;
    private const int MaximumNameLength = 40;
    private const int MaximumCount = 1000;
    private const double MaximumKilograms = 1000;

    public SharedContent? Outgoing { get; set; }

    public async Task<SharedContent?> FromPlanAsync(string planId)
    {
        if (!plans.IsUserPlan(planId) || await plans.FindAsync(planId) is not { } plan)
        {
            return null;
        }

        var content = SharedContent.Create();
        content.Plans.Add(new UserPlan { Plan = WithoutPerson(plan) });
        return content;
    }

    public async Task<SharedContent?> FromEquipmentAsync()
    {
        var content = SharedContent.Create();
        content.Equipment.AddRange(await equipment.GetItemsAsync());
        return content.Equipment.Count == 0 ? null : content;
    }

    public string Describe(SharedContent content)
    {
        var parts = content.Plans.Select(entry => localization.Format("Share_Plan", NameOf(entry.Plan))).ToList();
        if (content.Equipment.Count > 0)
        {
            parts.Add(localization.Format("Share_Equipment", content.Equipment.Count));
        }

        return string.Join(", ", parts);
    }

    public Task ShareFileAsync(SharedContent content) => sheet.ShareAsync(Describe(content), FileNameOf(content), content.ToJson());

    public Task<bool> SaveFileAsync(SharedContent content) => files.SaveAsync(FileNameOf(content), content.ToJson());

    public async Task<SharedContent?> OpenFileAsync()
    {
        await using var stream = await files.OpenAsync();
        if (stream is null)
        {
            return null;
        }

        SharedContent content;
        try
        {
            content = SharedContent.Read(await ReadAsync(stream));
        }
        catch (JsonException exception)
        {
            throw new ShareException(ShareProblem.Unreadable, exception);
        }

        Check(content);
        return content;
    }

    public void Check(SharedContent content)
    {
        if (content.App == BackupContent.AppName)
        {
            throw new ShareException(ShareProblem.IsBackup);
        }

        if (content.App != SharedContent.AppName || content.Format < 1)
        {
            throw new ShareException(ShareProblem.Unreadable);
        }

        if (content.Format > SharedContent.CurrentFormat)
        {
            throw new ShareException(ShareProblem.TooNew);
        }

        var isUsable = content.Plans.Count + content.Equipment.Count > 0
            && content.Equipment.All(item => Enum.IsDefined(item.Type) && item.Count is > 0 and <= MaximumCount && item.Kilograms is >= 0 and <= MaximumKilograms);
        if (!isUsable)
        {
            throw new ShareException(ShareProblem.Unreadable);
        }

        try
        {
            check.Check(BackupContent.From([.. content.Plans, .. content.Equipment]));
        }
        catch (BackupException exception)
        {
            throw new ShareException(exception.Problem == BackupProblem.TooNew ? ShareProblem.TooNew : ShareProblem.Unreadable, exception);
        }
    }

    public async Task<ImportResult> ImportAsync(SharedContent content)
    {
        Check(content);
        return new ImportResult(await AddPlansAsync(content.Plans), await AddEquipmentAsync(content.Equipment));
    }

    private async Task<int> AddPlansAsync(IReadOnlyList<UserPlan> shared)
    {
        var known = (await plans.GetPlansAsync()).Where(plan => plans.IsUserPlan(plan.Id)).Select(TextOf).ToHashSet();
        var added = 0;
        foreach (var plan in shared.Select(entry => entry.Plan))
        {
            if (!known.Add(TextOf(plan)))
            {
                continue;
            }

            // The same plan, but changed on one side: both stay.
            if (!plans.IsUserPlan(plan.Id) || await plans.FindAsync(plan.Id) is not null)
            {
                plan.Id = string.Empty;
            }

            await plans.SaveUserPlanAsync(plan);
            added++;
        }

        return added;
    }

    private async Task<int> AddEquipmentAsync(IReadOnlyList<EquipmentItem> shared)
    {
        var known = (await equipment.GetItemsAsync()).GroupBy(item => (item.Type, item.Kilograms)).ToDictionary(group => group.Key, group => group.Sum(item => item.Count));
        var added = 0;
        foreach (var group in shared.GroupBy(item => (item.Type, item.Kilograms)))
        {
            var missing = group.Sum(item => item.Count) - known.GetValueOrDefault(group.Key);
            if (missing > 0)
            {
                await equipment.AddAsync(group.Key.Type, group.Key.Kilograms, missing);
                added++;
            }
        }

        return added;
    }

    private static string TextOf(TrainingPlan plan)
    {
        var copy = WithoutPerson(plan);
        copy.Id = string.Empty;
        return Convert.ToBase64String(BackupContent.From([new UserPlan { Id = Guid.Empty, Plan = copy }]).ToJson());
    }

    /// <summary>A copy without what the user entered about their own level.</summary>
    private static TrainingPlan WithoutPerson(TrainingPlan plan) => new()
    {
        Id = plan.Id,
        Category = plan.Category,
        Level = plan.Level,
        Weeks = plan.Weeks,
        DaysPerWeek = plan.DaysPerWeek,
        WeeklyIncreasePercent = plan.WeeklyIncreasePercent,
        Name = plan.Name,
        Summary = plan.Summary,
        Workouts = plan.Workouts.Select(workout => new PlanWorkout
        {
            Name = workout.Name,
            Rounds = workout.Rounds,
            RestSeconds = workout.RestSeconds,
            Items = workout.Items.Select(item => new PlanItem { ExerciseId = item.ExerciseId, Amount = item.Amount }).ToList(),
        }).ToList(),
    };

    private string NameOf(TrainingPlan plan) => localization.Pick(plan.Name) ?? plan.Name.Values.FirstOrDefault() ?? string.Empty;

    private string FileNameOf(SharedContent content)
    {
        var name = content.Plans.Count > 0 ? NameOf(content.Plans[0].Plan) : localization["Nav_Equipment"];
        var safe = string.Concat(name.Select(letter => char.IsLetterOrDigit(letter) ? letter : '-')).Trim('-');
        return $"UniFit-{(safe.Length > MaximumNameLength ? safe[..MaximumNameLength] : safe)}.json";
    }

    private static async Task<byte[]> ReadAsync(Stream stream)
    {
        // Whatever the user picked, for example a video.
        using var memory = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = await stream.ReadAsync(buffer)) > 0)
        {
            memory.Write(buffer, 0, read);
            if (memory.Length > MaximumBytes)
            {
                throw new ShareException(ShareProblem.Unreadable);
            }
        }

        return memory.ToArray();
    }
}
