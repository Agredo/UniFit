using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace UniFit.Motion;

public sealed record GlbMaterial(string Name, Vector4 LinearColor, float Metallic, float Roughness);

/// <summary>The triangles of one material, counter-clockwise when seen from outside.</summary>
/// <param name="Joints">Four bone indices per vertex, empty without a skin.</param>
/// <param name="Weights">Their shares, empty without a skin.</param>
public sealed record GlbPart(int Material, Vector3[] Positions, Vector3[] Normals, byte[] Joints, Vector4[] Weights, ushort[] Indices);

public sealed record GlbNode(string Name, Vector3 Translation, Quaternion Rotation, int? Mesh);

/// <summary>
/// Reads the models in assets/figure. Covers just what tools/figure3d/build.py writes, not glTF in general.
/// </summary>
public sealed class GlbFile
{
    private const int HeaderLength = 12;
    private const int ChunkHeaderLength = 8;

    private GlbFile(JsonElement json, ReadOnlyMemory<byte> data)
    {
        Materials = [.. json.GetProperty("materials").EnumerateArray().Select(ReadMaterial)];
        Nodes = [.. json.GetProperty("nodes").EnumerateArray().Select(ReadNode)];
        Meshes = [.. json.GetProperty("meshes").EnumerateArray().Select(mesh =>
            (IReadOnlyList<GlbPart>)[.. mesh.GetProperty("primitives").EnumerateArray().Select(ReadPart)])];

        if (json.TryGetProperty("skins", out var skins))
        {
            Bones = [.. skins[0].GetProperty("joints").EnumerateArray().Select(joint => Nodes[joint.GetInt32()])];
            InverseBindMatrices = Read<Matrix4x4>(skins[0].GetProperty("inverseBindMatrices"));
        }

        GlbPart ReadPart(JsonElement part)
        {
            var attributes = part.GetProperty("attributes");
            return new GlbPart(
                part.GetProperty("material").GetInt32(),
                Read<Vector3>(attributes.GetProperty("POSITION")),
                Read<Vector3>(attributes.GetProperty("NORMAL")),
                attributes.TryGetProperty("JOINTS_0", out var joints) ? Read<byte>(joints) : [],
                attributes.TryGetProperty("WEIGHTS_0", out var weights) ? Read<Vector4>(weights) : [],
                Read<ushort>(part.GetProperty("indices")));
        }

        T[] Read<T>(JsonElement accessor)
            where T : unmanaged
        {
            var index = json.GetProperty("accessors")[accessor.GetInt32()].GetProperty("bufferView").GetInt32();
            var view = json.GetProperty("bufferViews")[index];
            var bytes = data.Span.Slice(view.GetProperty("byteOffset").GetInt32(), view.GetProperty("byteLength").GetInt32());
            return MemoryMarshal.Cast<byte, T>(bytes).ToArray();
        }
    }

    public IReadOnlyList<GlbMaterial> Materials { get; }
    public IReadOnlyList<GlbNode> Nodes { get; }
    public IReadOnlyList<IReadOnlyList<GlbPart>> Meshes { get; }

    /// <summary>Bones in the order of <see cref="GlbPart.Joints"/>; empty without a skin.</summary>
    public IReadOnlyList<GlbNode> Bones { get; } = [];

    /// <summary>From the model to each bone in the bind pose, for row vectors.</summary>
    public IReadOnlyList<Matrix4x4> InverseBindMatrices { get; } = [];

    public static GlbFile Load(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var bytes = memory.ToArray();
        if (bytes.Length < HeaderLength + ChunkHeaderLength || !bytes.AsSpan(0, 4).SequenceEqual("glTF"u8))
        {
            throw new InvalidDataException("This is not a GLB file.");
        }

        var jsonStart = HeaderLength + ChunkHeaderLength;
        var jsonLength = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(HeaderLength));
        using var document = JsonDocument.Parse(bytes.AsMemory(jsonStart, jsonLength));
        return new GlbFile(document.RootElement, bytes.AsMemory(jsonStart + jsonLength + ChunkHeaderLength));
    }

    private static GlbMaterial ReadMaterial(JsonElement material)
    {
        var surface = material.GetProperty("pbrMetallicRoughness");
        var color = Floats(surface, "baseColorFactor");
        return new GlbMaterial(
            material.GetProperty("name").GetString()!,
            new Vector4(color[0], color[1], color[2], color[3]),
            surface.GetProperty("metallicFactor").GetSingle(),
            surface.GetProperty("roughnessFactor").GetSingle());
    }

    private static GlbNode ReadNode(JsonElement node) => new(
        node.GetProperty("name").GetString()!,
        Floats(node, "translation") is [var x, var y, var z] ? new Vector3(x, y, z) : Vector3.Zero,
        Floats(node, "rotation") is [var i, var j, var k, var w] ? new Quaternion(i, j, k, w) : Quaternion.Identity,
        node.TryGetProperty("mesh", out var mesh) ? mesh.GetInt32() : null);

    private static float[] Floats(JsonElement element, string name) =>
        element.TryGetProperty(name, out var values) ? [.. values.EnumerateArray().Select(value => value.GetSingle())] : [];
}
