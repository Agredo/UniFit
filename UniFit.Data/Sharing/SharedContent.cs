using System.Text.Json;
using System.Text.Json.Serialization;
using UniFit.Data.Backup;
using UniFit.Models.Equipment;
using UniFit.Models.Plans;

namespace UniFit.Data.Sharing;

/// <summary>
/// Single things to give to somebody. Unlike a <see cref="BackupContent"/> it gets added and replaces nothing. The
/// name of the app differs, so that neither can be mistaken for the other.
/// </summary>
public sealed class SharedContent
{
    public const string AppName = "UniFit.Share";

    /// <summary>Raise it when an older app could no longer read it correctly.</summary>
    public const int CurrentFormat = 1;

    public required string App { get; set; }
    public required int Format { get; set; }
    public List<UserPlan> Plans { get; set; } = [];
    public List<EquipmentItem> Equipment { get; set; } = [];

    public static SharedContent Create() => new() { App = AppName, Format = CurrentFormat };

    public byte[] ToJson() => JsonSerializer.SerializeToUtf8Bytes(this, SharedJsonContext.Default.SharedContent);

    /// <exception cref="JsonException">It is something else, or damaged.</exception>
    public static SharedContent Read(byte[] json)
    {
        using var document = JsonDocument.Parse(WithoutMark(json));
        if (BackupContent.HasNull(document.RootElement))
        {
            throw new JsonException("The file contains null.");
        }

        return document.Deserialize(SharedJsonContext.Default.SharedContent) ?? throw new JsonException("The file is empty.");
    }

    // Some mail and storage apps put a byte order mark in front of texts.
    private static ReadOnlyMemory<byte> WithoutMark(byte[] json) =>
        json.AsSpan().StartsWith((ReadOnlySpan<byte>)[0xEF, 0xBB, 0xBF]) ? json.AsMemory(3) : json;
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(SharedContent))]
internal sealed partial class SharedJsonContext : JsonSerializerContext;
