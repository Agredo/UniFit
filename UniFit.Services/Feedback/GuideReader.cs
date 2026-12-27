using UniFit.Services.Settings;

namespace UniFit.Services.Feedback;

public sealed class GuideReader(ISpeechOutput speech, IAppSettings settings) : IGuideReader
{
    private IReadOnlyList<IReadOnlyList<string>> sections = [];
    private string? openId;
    private CancellationTokenSource? reading;

    public event EventHandler? Changed;

    public bool IsReading => reading is not null;

    public int Section { get; private set; } = -1;

    public bool HasFailed { get; private set; }

    public bool IsAutomatic
    {
        get => settings.ReadExercises;
        set => settings.ReadExercises = value;
    }

    public void Open(string id, IReadOnlyList<IReadOnlyList<string>> sections)
    {
        var isNew = id != openId;
        openId = id;
        this.sections = sections;
        if (isNew)
        {
            Stop();
            if (IsAutomatic)
            {
                Read();
            }
        }
    }

    public void Read(int from = 0)
    {
        reading?.Cancel();
        var current = reading = new CancellationTokenSource();
        HasFailed = false;
        _ = ReadAsync(from, current);
    }

    public void Stop()
    {
        reading?.Cancel();
        reading = null;
        Show(-1);
    }

    private async Task ReadAsync(int from, CancellationTokenSource current)
    {
        try
        {
            for (var index = from; index < sections.Count; index++)
            {
                Show(index);
                foreach (var line in sections[index])
                {
                    // Line by line gives natural pauses.
                    await speech.SpeakAsync(line, current.Token);
                    if (current.IsCancellationRequested)
                    {
                        return;
                    }
                }
            }
        }
        catch (Exception) when (current.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            // Some devices have no voice at all. The page says so, the text is still there to read.
            HasFailed = true;
        }

        reading = null;
        Show(-1);
    }

    private void Show(int section)
    {
        Section = section;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
