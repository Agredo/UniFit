using System.Numerics;
using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Games;
using Stride.Graphics;
using Stride.Input;
using Stride.Rendering;
using Stride.Rendering.Colors;
using Stride.Rendering.Compositing;
using Stride.Rendering.Images;
using Stride.Rendering.Lights;
using UniFit.Maui.Controls.Figure;
using UniFit.Models.Exercises;
using UniFit.Motion;
using UniFit.Services.Settings;

namespace UniFit.Maui.Figure3D;

/// <summary>
/// The scene with the figure, its equipment and a floor. Runs on its own thread; <see cref="Show"/> only
/// leaves the newest frame for it. Dragging turns the camera, a tap finds the muscle below it.
/// </summary>
internal sealed class FigureGame : Game
{
    private const float FieldOfView = 26;
    private const float DegreesPerWidth = 240;
    private const float GoldMetallic = .3f;
    private const float GoldRoughness = .38f;

    // Up to here it is a tap, in shares of the view. A finger never stays quite still.
    private const float TapDistance = .02f;
    private const float MaximumPitch = 60;
    private const float MinimumPitch = -4;

    // Colours of the app in sRGB, see SkiaFigureRenderer and Colors.xaml. Stride converts them itself.
    private static readonly Color4 Background = new(12 / 255f, 18 / 255f, 14 / 255f, 1f);
    private static readonly Color4 PrimaryColor = new(1f, 90 / 255f, 95 / 255f, 1f);
    private static readonly Color4 SecondaryColor = new(1f, 176 / 255f, 77 / 255f, 1f);
    private static readonly Color4 BrightGold = new(1f, 206 / 255f, 92 / 255f, 1f);
    private static readonly Color4 DarkGold = new(120 / 255f, 84 / 255f, 20 / 255f, 1f);

    // The usual orange would get lost on gold.
    private static readonly Color4 SecondaryOnGold = new(1f, 122 / 255f, 24 / 255f, 1f);

    private readonly FigureStyle style;
    private readonly bool isGolden;
    private readonly Dictionary<string, List<ModelComponent>> equipment = [];
    private readonly Dictionary<string, Model> equipmentModels = [];
    private readonly Dictionary<string, int> bones = [];

    private Scene scene = null!;
    private CameraComponent camera = null!;
    private ModelComponent figure = null!;
    private Entity floor = null!;
    private Material[] figureMaterials = [];
    private int[] muscleSlots = [];
    private Material primary = null!;
    private Material secondary = null!;

    private volatile FigureFrame? newest;
    private bool isLoaded;
    private bool hasPicture;
    private FigureFrame? shown;
    private MotionClip? framedClip;
    private float focusDepth;
    private float yaw;
    private float pitch;
    private FigurePicker picker = null!;
    private Vector2? grip;
    private Vector2 lastPointer;
    private bool isTurning;

    public FigureGame(FigureStyle style, bool isGolden)
    {
        this.style = style;
        this.isGolden = isGolden;
        AutoLoadDefaultSettings = false;
        GraphicsDeviceManager.PreferredGraphicsProfile = [GraphicsProfile.Level_10_0];
        GraphicsDeviceManager.ShaderProfile = GraphicsProfile.Level_10_0;
        GraphicsDeviceManager.PreferredDepthStencilFormat = PixelFormat.D24_UNorm_S8_UInt;
        GraphicsDeviceManager.PreferredColorSpace = ColorSpace.Linear;
    }

    /// <summary>The first picture is on screen. Until then the engine translates its shaders. Raised on the game thread.</summary>
    public event Action? FirstPictureShown;

    /// <summary>Raised on the game thread.</summary>
    public event Action<Muscle>? MuscleTapped;

    /// <summary>Called from the UI thread.</summary>
    public void Show(FigureFrame frame) => newest = frame;

    protected override async Task LoadContent()
    {
        await base.LoadContent();

        camera = new CameraComponent { VerticalFieldOfView = FieldOfView, NearClipPlane = .1f, FarClipPlane = 60 };
        SceneSystem.GraphicsCompositor = CreateCompositor(camera);

        scene = new Scene();
        scene.Entities.Add(new Entity("Camera") { camera });
        AddLight("Ambient", new LightAmbient { Color = new ColorRgbProvider(new Color3(.80f, .92f, .85f)) }, .38f, Vector3.UnitY);
        AddLight("Sun", new LightDirectional { Color = new ColorRgbProvider(new Color3(1f, 1f, 1f)), Shadow = { Enabled = true } }, .85f, new Vector3(.5f, 1f, .75f));
        AddLight("Rim", new LightDirectional { Color = new ColorRgbProvider(new Color3(.62f, 1f, .82f)) }, .30f, new Vector3(-.8f, .5f, -.7f));

        var loader = new ModelLoader(GraphicsDevice);
        LoadFigure(loader);
        LoadEquipment(loader);
        SceneSystem.SceneInstance = new SceneInstance(Services, scene);
        isLoaded = true;
    }

    protected override void Update(GameTime gameTime)
    {
        // Stride updates once before the content is loaded.
        if (isLoaded && newest is { } frame)
        {
            if (!ReferenceEquals(frame, shown))
            {
                Apply(frame);
                shown = frame;
            }

            MoveCamera(frame);
        }

        base.Update(gameTime);
    }

    protected override void EndDraw(bool present)
    {
        base.EndDraw(present);
        if (present && shown is not null && !hasPicture)
        {
            hasPicture = true;
            FirstPictureShown?.Invoke();
        }
    }

    private static GraphicsCompositor CreateCompositor(CameraComponent camera)
    {
        var compositor = GraphicsCompositorHelper.CreateDefault(enablePostEffects: true, camera: camera, clearColor: Background);

        // Smooth edges, but no tone mapping: the colours have to match the rest of the app.
        if (compositor.SingleView is ForwardRenderer { PostEffects: PostProcessingEffects effects })
        {
            effects.ColorTransforms.Transforms.Clear();
            effects.Antialiasing.Enabled = true;

            // Smooth the finished picture. The other order needs an effect that CreateDefault turns off, and stays black.
            effects.Bloom.StableConvolution = false;
        }

        return compositor;
    }

    private void AddLight(string name, ILight type, float intensity, Vector3 towards)
    {
        var entity = new Entity(name) { new LightComponent { Type = type, Intensity = intensity } };

        // Light shines along -z.
        var back = Vector3.Normalize(towards);
        var right = Vector3.Normalize(Vector3.Cross(MathF.Abs(back.Y) > .99f ? Vector3.UnitZ : Vector3.UnitY, back));
        entity.Transform.Rotation = RotationOf(right, Vector3.Cross(back, right), back);
        scene.Entities.Add(entity);
    }

    private void LoadFigure(ModelLoader loader)
    {
        var file = ModelLoader.Read(style == FigureStyle.Female ? "unifit-figure-female.glb" : "unifit-figure-male.glb");
        picker = new FigurePicker(file);
        figureMaterials = [.. file.Materials.Select(material => isGolden ? CreateGold(loader, material) : loader.CreateMaterial(material))];
        primary = loader.CreateMaterial(PrimaryColor, 0, .6f);
        secondary = loader.CreateMaterial(isGolden ? SecondaryOnGold : SecondaryColor, 0, .6f);

        var names = file.Materials.Select(material => material.Name).ToList();
        muscleSlots = [.. Enum.GetNames<Muscle>().Select(name => names.IndexOf(name))];
        for (var i = 0; i < file.Bones.Count; i++)
        {
            bones[file.Bones[i].Name] = i + 1;
        }

        figure = new ModelComponent(loader.CreateModel(file, file.Meshes[0], figureMaterials));

        // The matrices come from the exercise, Stride must not build them from its own values.
        var nodes = figure.Skeleton.NodeTransformations;
        for (var i = 1; i < nodes.Length; i++)
        {
            nodes[i].Flags &= ~ModelNodeFlags.EnableTransform;
        }

        scene.Entities.Add(new Entity("Figure") { figure });
    }

    /// <summary>Skin and shoes turn into gold, hair and clothes into bronze: what was dark stays darker.</summary>
    private static Material CreateGold(ModelLoader loader, GlbMaterial material)
    {
        var color = material.LinearColor;
        var brightness = (.2126f * color.X) + (.7152f * color.Y) + (.0722f * color.Z);
        return loader.CreateMaterial(Color4.Lerp(DarkGold, BrightGold, MathF.Min(1, brightness / .7f)), GoldMetallic, GoldRoughness);
    }

    private void LoadEquipment(ModelLoader loader)
    {
        var file = ModelLoader.Read("unifit-equipment.glb");
        var materials = file.Materials.Select(material => loader.CreateMaterial(material)).ToList();
        foreach (var node in file.Nodes.Where(node => node.Mesh is not null))
        {
            equipmentModels[node.Name] = loader.CreateModel(file, file.Meshes[node.Mesh!.Value], materials);
        }

        floor = new Entity("Floor") { new ModelComponent(equipmentModels["Floor"]) };
        scene.Entities.Add(floor);
    }

    private void Apply(FigureFrame frame)
    {
        var nodes = figure.Skeleton.NodeTransformations;
        foreach (var (bone, world) in FigureRig.Place(frame.Clip, frame.Pose))
        {
            nodes[bones[bone]].LocalMatrix = world;
        }

        if (shown is null || shown.Highlight != frame.Highlight)
        {
            foreach (var muscle in Enum.GetValues<Muscle>())
            {
                var slot = muscleSlots[(int)muscle];
                figure.Materials[slot] = frame.Highlight.Primary.Contains(muscle) ? primary
                    : frame.Highlight.Secondary.Contains(muscle) ? secondary
                    : figureMaterials[slot];
            }
        }

        PlaceEquipment(EquipmentRig.Place(frame.Clip, frame.Pose));
    }

    private void PlaceEquipment(IReadOnlyList<EquipmentPlacement> placements)
    {
        foreach (var component in equipment.Values.SelectMany(components => components))
        {
            component.Enabled = false;
        }

        foreach (var group in placements.GroupBy(placement => placement.Model))
        {
            if (!equipment.TryGetValue(group.Key, out var components))
            {
                equipment[group.Key] = components = [];
            }

            foreach (var (placement, i) in group.Select((placement, i) => (placement, i)))
            {
                if (i == components.Count)
                {
                    var component = new ModelComponent(equipmentModels[group.Key]);
                    components.Add(component);
                    var entity = new Entity(group.Key) { component };
                    entity.Transform.UseTRS = false;
                    scene.Entities.Add(entity);
                }

                components[i].Enabled = true;
                components[i].Entity.Transform.LocalMatrix = placement.World;
            }
        }
    }

    private void MoveCamera(FigureFrame frame)
    {
        // The view fits a clip once, so that the figure keeps its size during the loop.
        if (!ReferenceEquals(framedClip, frame.Clip))
        {
            framedClip = frame.Clip;
            focusDepth = frame.Pose.Joints.Average(joint => frame.Camera.Project(joint).Z);
            yaw = 0;
            pitch = 0;
        }

        var isTap = ReadPointer();
        pitch = Math.Clamp(frame.Camera.Pitch + pitch, MinimumPitch, MaximumPitch) - frame.Camera.Pitch;

        var bounds = frame.Bounds;
        var (right, up, back) = AxesOf(frame.Camera.Yaw, frame.Camera.Pitch);
        var focus = (right * ((bounds.MinX + bounds.MaxX) / 2)) + (up * ((bounds.MinY + bounds.MaxY) / 2)) + (back * focusDepth);

        floor.Transform.Position = new Vector3(focus.X, 0, focus.Z);

        var size = GraphicsDevice.Presenter?.BackBuffer;
        var aspect = size is { Height: > 0 } ? size.Width / (float)size.Height : 1;
        var tangent = MathF.Tan(FieldOfView / 2 * MathF.PI / 180);
        var distance = (MathF.Max((bounds.MaxY - bounds.MinY) / 2, (bounds.MaxX - bounds.MinX) / 2 / aspect) / tangent) + .4f;

        (right, up, back) = AxesOf(frame.Camera.Yaw + yaw, frame.Camera.Pitch + pitch);
        camera.Entity.Transform.Position = focus + (back * distance);
        camera.Entity.Transform.Rotation = RotationOf(right, up, back);

        if (isTap)
        {
            // From the middle of the picture, whose height is known, to the pointer.
            var direction = Vector3.Normalize((right * (((2 * lastPointer.X) - 1) * aspect * tangent)) + (up * ((1 - (2 * lastPointer.Y)) * tangent)) - back);
            if (picker.At(camera.Entity.Transform.Position, direction, FigureRig.Place(frame.Clip, frame.Pose)) is { } muscle)
            {
                MuscleTapped?.Invoke(muscle);
            }
        }
    }

    /// <summary>The mouse and the first finger both move the pointer.</summary>
    /// <returns>True when a tap has just ended.</returns>
    private bool ReadPointer()
    {
        // Not Input.MouseDelta: when a finger comes down, that contains the way from where the last one left.
        var pointer = Input.MousePosition;
        var isDown = Input.IsMouseButtonDown(MouseButton.Left);
        if (grip is null && (isDown || Input.IsMouseButtonPressed(MouseButton.Left)))
        {
            grip = lastPointer = pointer;
            isTurning = false;
        }

        if (grip is not { } start)
        {
            return false;
        }

        isTurning |= Vector2.Distance(start, pointer) > TapDistance;
        if (isTurning)
        {
            yaw -= (pointer.X - lastPointer.X) * DegreesPerWidth;
            pitch += (pointer.Y - lastPointer.Y) * DegreesPerWidth / 2;
            lastPointer = pointer;
        }

        if (isDown)
        {
            return false;
        }

        grip = null;
        return !isTurning;
    }

    /// <summary>The axes of <see cref="UniFit.Motion.Camera"/> in the scene.</summary>
    private static (Vector3 Right, Vector3 Up, Vector3 Back) AxesOf(float yaw, float pitch)
    {
        var (sinYaw, cosYaw) = MathF.SinCos(yaw * MathF.PI / 180);
        var (sinPitch, cosPitch) = MathF.SinCos(pitch * MathF.PI / 180);
        return (
            new Vector3(cosYaw, 0, -sinYaw),
            new Vector3(-sinYaw * sinPitch, cosPitch, -cosYaw * sinPitch),
            new Vector3(sinYaw * cosPitch, sinPitch, cosYaw * cosPitch));
    }

    private static Quaternion RotationOf(Vector3 right, Vector3 up, Vector3 back) =>
        Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            right.X, right.Y, right.Z, 0,
            up.X, up.Y, up.Z, 0,
            back.X, back.Y, back.Z, 0,
            0, 0, 0, 1));
}
