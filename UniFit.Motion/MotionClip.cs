using System.Text.Json.Serialization;

namespace UniFit.Motion;

public enum EffectorSpace
{
    /// <summary>Metres in the scene: x = where the figure looks, y = up, z = its right side.</summary>
    World,

    /// <summary>Offset from the shoulder or hip: along the spine, to the front, to the right.</summary>
    Chest,
}

/// <summary>
/// One looping exercise motion in 3D. Nothing in here knows how it is drawn: the 2D renderer projects
/// it, a 3D renderer can place bones directly at the solved joints.
/// </summary>
public sealed class MotionClip
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Length of one loop in seconds.</summary>
    public float Duration { get; set; } = 2;

    /// <summary>Default camera: 0 = seen from the side, 90 = from the front.</summary>
    public float Yaw { get; set; }

    public float Pitch { get; set; }
    public EffectorSpace HandSpace { get; set; }
    public EffectorSpace FootSpace { get; set; }
    public List<MotionProp> Props { get; set; } = [];

    /// <summary>Weights in the hands, or null.</summary>
    public HeldWeight? Held { get; set; }

    /// <summary>The palms face the head instead of the feet, as in a biceps curl or a chin-up.</summary>
    public bool Underhand { get; set; }

    public List<PoseKey> Keys { get; set; } = [];

    /// <summary>The figure hangs from a bar.</summary>
    [JsonIgnore]
    public bool HasPullUpBar => Props.Any(prop => prop.Type == "bar");

    /// <summary>A bar runs across the body, so both hands have to line up with it.</summary>
    [JsonIgnore]
    internal bool GripsAcross => Held is { } held
        ? held.Kind != HeldKind.Dumbbell && held.Axis is [_, _, var z] && MathF.Abs(z) > .5f
        : HasPullUpBar;

    /// <summary>Whether a hand is closed around something.</summary>
    public bool GripsWith(bool isRight) => Held is { } held ? isRight || !held.OneHand : HasPullUpBar;
}

/// <summary>
/// Scenery that belongs to the exercise: a "wall" at <see cref="X"/>, a pull-up "bar" at X and Y, or a
/// "bench" that starts at X, is Y high and <see cref="Length"/> long.
/// </summary>
public sealed class MotionProp
{
    public string Type { get; set; } = string.Empty;
    public float X { get; set; }
    public float Y { get; set; }
    public float Length { get; set; }
}

/// <summary>
/// A key pose. Hands and feet are given as targets, the solver bends elbows and knees. That keeps
/// hands and feet planted on the floor between two keys. Angles are degrees, 0 = +x, 90 = up.
/// </summary>
public sealed class PoseKey
{
    /// <summary>Position in the loop, 0 to 1.</summary>
    public float T { get; set; }

    public float[] Pelvis { get; set; } = [0, 0, 0];

    /// <summary>Direction of the lower and the upper spine.</summary>
    public float[] Spine { get; set; } = [90, 90];

    public float Head { get; set; } = 90;

    /// <summary>Rotation of the whole trunk around the spine.</summary>
    public float Roll { get; set; }

    /// <summary>Extra rotation of the shoulders against the hips.</summary>
    public float Twist { get; set; }

    public float[] HandR { get; set; } = [0, 0, 0];
    public float[] HandL { get; set; } = [0, 0, 0];
    public float[] ElbowR { get; set; } = [-1, 0, 0];
    public float[] ElbowL { get; set; } = [-1, 0, 0];
    public float[] AnkleR { get; set; } = [0, 0, 0];
    public float[] AnkleL { get; set; } = [0, 0, 0];
    public float[] KneeR { get; set; } = [1, 0, 0];
    public float[] KneeL { get; set; } = [1, 0, 0];
    public float FootR { get; set; }
    public float FootL { get; set; }

    /// <summary>Direction of the hands; null lets them continue the forearm.</summary>
    public float? Palm { get; set; }

    /// <summary>Detours on the way to the next key; null goes straight there.</summary>
    public MotionLift? Lift { get; set; }
}

/// <summary>
/// How far hands, ankles and pelvis swing out halfway to the next key, in metres, and the spine in degrees. Leads them around
/// whatever is in the way: hands over the thighs, a barbell past the knees.
/// </summary>
public sealed class MotionLift
{
    public float[]? Pelvis { get; set; }
    public float[]? Spine { get; set; }
    public float[]? HandR { get; set; }
    public float[]? HandL { get; set; }
    public float[]? AnkleR { get; set; }
    public float[]? AnkleL { get; set; }
}
