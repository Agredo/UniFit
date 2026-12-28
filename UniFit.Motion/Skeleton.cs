using System.Numerics;

namespace UniFit.Motion;

public enum Joint
{
    Pelvis, Waist, Chest, Head,
    ShoulderR, ElbowR, WristR, HandTipR,
    ShoulderL, ElbowL, WristL, HandTipL,
    HipR, KneeR, AnkleR, ToeR,
    HipL, KneeL, AnkleL, ToeL,
}

public enum Segment
{
    Lumbar, Thorax, Head,
    UpperArmR, ForearmR, ThighR, ShinR,
    UpperArmL, ForearmL, ThighL, ShinL,
    HandR, FootR, HandL, FootL,
}

/// <summary>Orientation of a segment: where it points and which way its front faces.</summary>
public readonly record struct SegmentFrame(Vector3 Direction, Vector3 Front);

/// <summary>Body proportions in metres for a figure of about 1.75 m.</summary>
public static class Proportions
{
    public const float Thigh = .43f;
    public const float Shin = .43f;
    public const float Foot = .19f;
    public const float Lumbar = .24f;
    public const float Thorax = .26f;
    public const float Neck = .225f;
    public const float UpperArm = .29f;
    public const float Forearm = .26f;
    public const float Hand = .09f;
    public const float HipHalf = .09f;
    public const float ShoulderHalf = .17f;

    public static float LengthOf(Segment segment) => segment switch
    {
        Segment.Lumbar => Lumbar,
        Segment.Thorax => Thorax,
        Segment.Head => Neck,
        Segment.UpperArmR or Segment.UpperArmL => UpperArm,
        Segment.ForearmR or Segment.ForearmL => Forearm,
        Segment.HandR or Segment.HandL => Hand,
        Segment.ThighR or Segment.ThighL => Thigh,
        Segment.FootR or Segment.FootL => Foot,
        _ => Shin,
    };
}

/// <summary>All joints and segment orientations of one moment, in 3D.</summary>
public sealed class SkeletonPose
{
    private readonly Vector3[] joints = new Vector3[Enum.GetValues<Joint>().Length];
    private readonly SegmentFrame[] segments = new SegmentFrame[Enum.GetValues<Segment>().Length];

    public Vector3 this[Joint joint]
    {
        get => joints[(int)joint];
        internal set => joints[(int)joint] = value;
    }

    public SegmentFrame this[Segment segment]
    {
        get => segments[(int)segment];
        internal set => segments[(int)segment] = value;
    }

    /// <summary>How far a hand or foot target was out of reach. 0 in a well-made clip.</summary>
    public float ReachError { get; internal set; }

    public IReadOnlyList<Vector3> Joints => joints;

    /// <summary>The joint a segment starts at.</summary>
    public static Joint OriginOf(Segment segment) => segment switch
    {
        Segment.Lumbar => Joint.Pelvis,
        Segment.Thorax => Joint.Waist,
        Segment.Head => Joint.Chest,
        Segment.UpperArmR => Joint.ShoulderR,
        Segment.UpperArmL => Joint.ShoulderL,
        Segment.ForearmR => Joint.ElbowR,
        Segment.ForearmL => Joint.ElbowL,
        Segment.ThighR => Joint.HipR,
        Segment.ThighL => Joint.HipL,
        Segment.ShinR => Joint.KneeR,
        Segment.HandR => Joint.WristR,
        Segment.HandL => Joint.WristL,
        Segment.FootR => Joint.AnkleR,
        Segment.FootL => Joint.AnkleL,
        _ => Joint.KneeL,
    };
}
