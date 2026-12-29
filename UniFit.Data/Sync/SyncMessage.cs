using System.Text.Json;
using System.Text.Json.Serialization;
using UniFit.Data.Backup;
using UniFit.Data.Repository;
using UniFit.Data.Sharing;

namespace UniFit.Data.Sync;

/// <summary>What happens to the data, seen from the device that starts it.</summary>
public enum SyncMode
{
    /// <summary>Both devices have the same afterwards, and nothing gets lost.</summary>
    Merge,

    /// <summary>The other device gets what is here and loses its own.</summary>
    ReplaceThere,

    /// <summary>This device gets what is there and loses its own.</summary>
    ReplaceHere,
}

public enum SyncAnswer
{
    Done,

    /// <summary>The person at the other device said no.</summary>
    Refused,

    /// <summary>One of the two apps is older and does not understand the data.</summary>
    TooNew,

    /// <summary>Without the right time nobody can tell which change is the newer one.</summary>
    ClocksDiffer,

    /// <summary>The data arrived damaged.</summary>
    Unreadable,
}

/// <summary>The request and the answer. A request either syncs the chosen parts or shares single things.</summary>
public sealed class SyncMessage
{
    /// <summary>Raise it when an older app could no longer read the message correctly.</summary>
    public const int CurrentFormat = 3;

    public int Format { get; set; } = CurrentFormat;

    /// <summary>The clock of the sender, Unix time in milliseconds.</summary>
    public long Now { get; set; }

    public SyncMode? Mode { get; set; }
    public SyncParts Parts { get; set; }
    public SyncAnswer? Answer { get; set; }
    public BackupContent? Data { get; set; }
    public List<EntityChange>? Changes { get; set; }

    /// <summary>When the settings in <see cref="Data"/> were changed, Unix time in milliseconds.</summary>
    public long SettingsChangedAt { get; set; }

    public SharedContent? Shared { get; set; }

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, SyncJsonContext.Default.SyncMessage);

    /// <exception cref="JsonException">The message is damaged.</exception>
    public static SyncMessage Read(byte[] json)
    {
        using var document = JsonDocument.Parse(json);
        if (BackupContent.HasNull(document.RootElement))
        {
            throw new JsonException("The message contains null.");
        }

        return document.Deserialize(SyncJsonContext.Default.SyncMessage) ?? throw new JsonException("The message is empty.");
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SyncMessage))]
internal sealed partial class SyncJsonContext : JsonSerializerContext;
