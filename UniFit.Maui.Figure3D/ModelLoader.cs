using System.Numerics;
using System.Runtime.InteropServices;
using Stride.Core.Mathematics;
using Stride.Graphics;
using Stride.Rendering;
using Stride.Rendering.Materials;
using Stride.Rendering.Materials.ComputeColors;
using UniFit.Motion;
using Buffer = Stride.Graphics.Buffer;

namespace UniFit.Maui.Figure3D;

/// <summary>Turns the files in assets/figure into Stride models, without the asset pipeline.</summary>
internal sealed class ModelLoader(GraphicsDevice device)
{
    private static readonly VertexDeclaration RigidLayout = new(
        VertexElement.Position<Vector3>(),
        VertexElement.Normal<Vector3>());

    private static readonly VertexDeclaration SkinnedLayout = new(
        VertexElement.Position<Vector3>(),
        VertexElement.Normal<Vector3>(),
        new VertexElement("BLENDINDICES", 0, PixelFormat.R8G8B8A8_UInt),
        new VertexElement("BLENDWEIGHT", 0, PixelFormat.R32G32B32A32_Float));

    public static GlbFile Read(string file)
    {
        using var stream = typeof(ModelLoader).Assembly.GetManifestResourceStream(file)
            ?? throw new InvalidOperationException($"The model '{file}' is missing.");
        return GlbFile.Load(stream);
    }

    /// <summary>glTF colours are linear, Stride expects sRGB.</summary>
    public Material CreateMaterial(GlbMaterial material) => CreateMaterial(
        new Color4(material.LinearColor.X, material.LinearColor.Y, material.LinearColor.Z, material.LinearColor.W).ToSRgb(),
        material.Metallic,
        material.Roughness);

    public Material CreateMaterial(Color4 color, float metallic, float roughness) =>
        Material.New(device, new MaterialDescriptor
        {
            Attributes =
            {
                Diffuse = new MaterialDiffuseMapFeature(new ComputeColor(color)),
                DiffuseModel = new MaterialDiffuseLambertModelFeature(),
                MicroSurface = new MaterialGlossinessMapFeature(new ComputeFloat(1 - roughness)),
                Specular = new MaterialMetalnessMapFeature(new ComputeFloat(metallic)),
                // The default environment needs a texture from the asset database.
                SpecularModel = new MaterialSpecularMicrofacetModelFeature { Environment = new MaterialSpecularMicrofacetEnvironmentGGXPolynomial() },
            },
        });

    /// <summary>One material slot per material of the file, one mesh per part.</summary>
    public Model CreateModel(GlbFile file, IReadOnlyList<GlbPart> parts, IReadOnlyList<Material> materials)
    {
        var model = new Model();
        foreach (var material in materials)
        {
            model.Materials.Add(new MaterialInstance(material));
        }

        // Node 0 is the entity itself, the bones hang below it.
        if (file.Bones.Count > 0)
        {
            model.Skeleton = new Skeleton
            {
                Nodes =
                [
                    Node("Root", -1),
                    .. file.Bones.Select(bone => Node(bone.Name, 0)),
                ],
            };
        }

        foreach (var part in parts)
        {
            var mesh = CreateMesh(file, part);
            model.Meshes.Add(mesh);
            model.BoundingBox = model.Meshes.Count == 1 ? mesh.BoundingBox : BoundingBox.Merge(model.BoundingBox, mesh.BoundingBox);
        }

        model.BoundingSphere = BoundingSphere.FromBox(model.BoundingBox);
        return model;
    }

    private static ModelNodeDefinition Node(string name, int parent) => new()
    {
        Name = name,
        ParentIndex = parent,
        Transform = { Position = Vector3.Zero, Rotation = Quaternion.Identity, Scale = Vector3.One },
        Flags = ModelNodeFlags.Default,
    };

    private Mesh CreateMesh(GlbFile file, GlbPart part)
    {
        // glTF winds its triangles the other way round.
        var indices = (ushort[])part.Indices.Clone();
        for (var i = 0; i < indices.Length; i += 3)
        {
            (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);
        }

        var isSkinned = part.Joints.Length > 0;
        var vertices = isSkinned ? Bytes(Skinned(part)) : Bytes(Rigid(part));
        var layout = isSkinned ? SkinnedLayout : RigidLayout;
        var box = new BoundingBox(
            part.Positions.Aggregate(Vector3.Min),
            part.Positions.Aggregate(Vector3.Max));

        var mesh = new Mesh
        {
            MaterialIndex = part.Material,
            BoundingBox = box,
            BoundingSphere = BoundingSphere.FromBox(box),
            Draw = new MeshDraw
            {
                PrimitiveType = PrimitiveType.TriangleList,
                DrawCount = indices.Length,
                VertexBuffers = [new VertexBufferBinding(Buffer.Vertex.New(device, new ReadOnlySpan<byte>(vertices)), layout, part.Positions.Length)],
                IndexBuffer = new IndexBufferBinding(Buffer.Index.New(device, indices), false, indices.Length),
            },
        };

        if (isSkinned)
        {
            mesh.Skinning = new MeshSkinningDefinition
            {
                Bones = [.. file.InverseBindMatrices.Select((matrix, i) => new MeshBoneDefinition { NodeIndex = i + 1, LinkToMeshMatrix = matrix })],
            };
            mesh.Parameters.Set(MaterialKeys.HasSkinningPosition, true);
            mesh.Parameters.Set(MaterialKeys.HasSkinningNormal, true);
        }

        return mesh;
    }

    private static byte[] Bytes<T>(T[] vertices)
        where T : unmanaged => MemoryMarshal.AsBytes(vertices.AsSpan()).ToArray();

    private static RigidVertex[] Rigid(GlbPart part) =>
        [.. part.Positions.Select((position, i) => new RigidVertex(position, part.Normals[i]))];

    private static SkinnedVertex[] Skinned(GlbPart part)
    {
        var joints = MemoryMarshal.Cast<byte, uint>(part.Joints);
        var vertices = new SkinnedVertex[part.Positions.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            vertices[i] = new SkinnedVertex(part.Positions[i], part.Normals[i], joints[i], part.Weights[i]);
        }

        return vertices;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private readonly record struct RigidVertex(Vector3 Position, Vector3 Normal);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private readonly record struct SkinnedVertex(Vector3 Position, Vector3 Normal, uint Joints, Vector4 Weights);
}
