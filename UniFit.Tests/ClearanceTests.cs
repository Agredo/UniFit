using System.Numerics;
using UniFit.Data.Content;
using UniFit.Motion;
using Xunit;

namespace UniFit.Tests;

/// <summary>
/// Nothing may pass through anything else: that looks wrong and teaches a wrong movement. The limbs are
/// simple capsules here, thinner than the real body. tools/figure3d/clearance.py measures the full figures
/// to the millimetre, loosen.py repairs a clip.
/// </summary>
public class ClearanceTests
{
    private const int Samples = 40;

    // Arms may rest on a leg, and flesh gives way.
    private const float Contact = .015f;

    private static readonly (Segment Segment, float Radius)[] Limbs =
    [
        (Segment.UpperArmR, .034f), (Segment.ForearmR, .026f), (Segment.ThighR, .055f), (Segment.ShinR, .036f),
        (Segment.UpperArmL, .034f), (Segment.ForearmL, .026f), (Segment.ThighL, .055f), (Segment.ShinL, .036f),
    ];

    private static readonly Dictionary<string, (float Half, float Radius)> Bars = new()
    {
        [nameof(HeldKind.Barbell)] = (.58f, .0145f),
        [nameof(HeldKind.CurlBar)] = (.37f, .0135f),
        [nameof(HeldKind.Dumbbell)] = (.105f, .0145f),
    };

    private readonly ContentCatalog content = new();

    [Fact]
    public void Limbs_do_not_pass_through_each_other()
    {
        foreach (var (clip, phase, pose) in AllPoses())
        {
            for (var i = 0; i < Limbs.Length; i++)
            {
                for (var j = i + 1; j < Limbs.Length; j++)
                {
                    if (!AreConnected(Limbs[i].Segment, Limbs[j].Segment))
                    {
                        AssertApart(clip, phase, LimbOf(pose, Limbs[i]), LimbOf(pose, Limbs[j]));
                    }
                }

                if (Limbs[i].Segment is Segment.ForearmR or Segment.ForearmL or Segment.ShinR or Segment.ShinL)
                {
                    AssertApart(clip, phase, LimbOf(pose, Limbs[i]), TrunkOf(pose));
                }
            }
        }
    }

    [Fact]
    public void Bars_do_not_pass_through_the_body()
    {
        foreach (var (clip, phase, pose) in AllPoses())
        {
            foreach (var (model, world) in EquipmentRig.Place(clip, pose))
            {
                if (!Bars.TryGetValue(model, out var size))
                {
                    continue;
                }

                var half = Vector3.TransformNormal(new Vector3(0, size.Half, 0), world);
                var bar = new Capsule(model, world.Translation - half, world.Translation + half, size.Radius);
                AssertApart(clip, phase, bar, TrunkOf(pose));
                foreach (var limb in Limbs.Where(limb => limb.Segment is Segment.ThighR or Segment.ThighL or Segment.ShinR or Segment.ShinL))
                {
                    AssertApart(clip, phase, bar, LimbOf(pose, limb));
                }
            }
        }
    }

    private readonly record struct Capsule(string Name, Vector3 From, Vector3 To, float Radius);

    private static Capsule LimbOf(SkeletonPose pose, (Segment Segment, float Radius) limb)
    {
        var from = pose[SkeletonPose.OriginOf(limb.Segment)];
        return new Capsule(limb.Segment.ToString(), from, from + (pose[limb.Segment].Direction * Proportions.LengthOf(limb.Segment)), limb.Radius);
    }

    private static Capsule TrunkOf(SkeletonPose pose) =>
        new("Trunk", pose[Joint.Pelvis], pose[Joint.Waist] + (pose[Segment.Thorax].Direction * .15f), .08f);

    private static bool AreConnected(Segment a, Segment b) => (a, b) is
        (Segment.UpperArmR, Segment.ForearmR) or (Segment.ThighR, Segment.ShinR)
        or (Segment.UpperArmL, Segment.ForearmL) or (Segment.ThighL, Segment.ShinL);

    private static void AssertApart(MotionClip clip, float phase, Capsule a, Capsule b)
    {
        var gap = Distance(a, b) - a.Radius - b.Radius;
        Assert.True(gap > -Contact, $"{clip.Id} at {phase:0.00}: {a.Name} is {-gap * 1000:0} mm inside {b.Name}.");
    }

    /// <summary>Shortest distance between two line segments.</summary>
    private static float Distance(Capsule a, Capsule b)
    {
        var (u, v, w) = (a.To - a.From, b.To - b.From, a.From - b.From);
        var (uu, vv, uv, uw, vw) = (Vector3.Dot(u, u), Vector3.Dot(v, v), Vector3.Dot(u, v), Vector3.Dot(u, w), Vector3.Dot(v, w));
        var parallel = (uu * vv) - (uv * uv);
        var s = parallel > 1e-9f ? Math.Clamp(((uv * vw) - (uw * vv)) / parallel, 0, 1) : 0;
        var t = ((uv * s) + vw) / vv;
        if (t is < 0 or > 1)
        {
            t = Math.Clamp(t, 0, 1);
            s = Math.Clamp(((uv * t) - uw) / uu, 0, 1);
        }

        return Vector3.Distance(a.From + (u * s), b.From + (v * t));
    }

    private IEnumerable<(MotionClip Clip, float Phase, SkeletonPose Pose)> AllPoses() =>
        from clip in content.Clips
        from sample in Enumerable.Range(0, Samples)
        let phase = sample / (float)Samples
        select (clip, phase, PoseSolver.Solve(ClipSampler.Sample(clip, phase), clip));
}
