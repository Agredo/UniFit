using System.Numerics;
using UniFit.Data.Content;
using UniFit.Motion;
using Xunit;

namespace UniFit.Tests;

public class MotionTests
{
    private const int Samples = 20;
    private readonly ContentCatalog content = new();

    [Fact]
    public void Hands_and_feet_reach_their_targets()
    {
        foreach (var (clip, pose) in AllPoses())
        {
            Assert.True(pose.ReachError < .06f, $"{clip.Id} misses a target by {pose.ReachError:0.00} m.");
        }
    }

    [Fact]
    public void Nobody_sinks_into_the_floor()
    {
        foreach (var (clip, pose) in AllPoses())
        {
            Assert.True(pose.Joints.Min(joint => joint.Y) > -.06f, clip.Id);
        }
    }

    [Fact]
    public void Limbs_keep_their_length()
    {
        foreach (var (clip, pose) in AllPoses())
        {
            Assert.Equal(Proportions.Thigh, Vector3.Distance(pose[Joint.HipR], pose[Joint.KneeR]), .002f);
            Assert.Equal(Proportions.Shin, Vector3.Distance(pose[Joint.KneeL], pose[Joint.AnkleL]), .002f);
            Assert.Equal(Proportions.UpperArm, Vector3.Distance(pose[Joint.ShoulderL], pose[Joint.ElbowL]), .002f);
            Assert.Equal(Proportions.Forearm, Vector3.Distance(pose[Joint.ElbowR], pose[Joint.WristR]), .002f);
        }
    }

    [Fact]
    public void Loops_close_without_a_jump()
    {
        foreach (var clip in content.Clips)
        {
            var first = PoseSolver.Solve(clip.Keys[0], clip);
            var last = PoseSolver.Solve(clip.Keys[^1], clip);
            Assert.All(first.Joints.Zip(last.Joints), pair => Assert.True(Vector3.Distance(pair.First, pair.Second) < .001f, clip.Id));
        }
    }

    private IEnumerable<(MotionClip Clip, SkeletonPose Pose)> AllPoses() =>
        from clip in content.Clips
        from sample in Enumerable.Range(0, Samples)
        select (clip, PoseSolver.Solve(ClipSampler.Sample(clip, sample / (float)Samples), clip));
}
