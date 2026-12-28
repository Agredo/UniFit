using System.Numerics;

namespace UniFit.Motion;

/// <summary>Turns a key pose into joint positions. Elbows and knees come from two-bone inverse kinematics.</summary>
public static class PoseSolver
{
    public static SkeletonPose Solve(PoseKey key, MotionClip clip)
    {
        var pose = new SkeletonPose();

        var lower = Direction(key.Spine[0]);
        var upper = Direction(key.Spine[1]);
        var headUp = Direction(key.Head);
        var hipRight = Rotate(Vector3.UnitZ, lower, key.Roll);
        var shoulderRight = Rotate(Vector3.UnitZ, upper, key.Roll + key.Twist);
        var headRight = Rotate(Vector3.UnitZ, headUp, key.Roll + key.Twist);

        var pelvis = ToVector(key.Pelvis);
        var waist = pelvis + (lower * Proportions.Lumbar);
        var chest = waist + (upper * Proportions.Thorax);

        pose[Joint.Pelvis] = pelvis;
        pose[Joint.Waist] = waist;
        pose[Joint.Chest] = chest;
        pose[Joint.Head] = chest + (headUp * Proportions.Neck);
        pose[Segment.Lumbar] = new SegmentFrame(lower, Vector3.Cross(lower, hipRight));
        pose[Segment.Thorax] = new SegmentFrame(upper, Vector3.Cross(upper, shoulderRight));
        pose[Segment.Head] = new SegmentFrame(headUp, Vector3.Cross(headUp, headRight));

        SolveArm(pose, clip, key, upper, shoulderRight, chest, isRight: true);
        SolveArm(pose, clip, key, upper, shoulderRight, chest, isRight: false);
        SolveLeg(pose, clip, key, lower, hipRight, pelvis, isRight: true);
        SolveLeg(pose, clip, key, lower, hipRight, pelvis, isRight: false);
        return pose;
    }

    private static void SolveArm(SkeletonPose pose, MotionClip clip, PoseKey key, Vector3 up, Vector3 right, Vector3 chest, bool isRight)
    {
        var shoulder = chest + (right * (isRight ? Proportions.ShoulderHalf : -Proportions.ShoulderHalf));
        var target = Place(clip.HandSpace, shoulder, up, right, isRight ? key.HandR : key.HandL);
        var pole = Orient(clip.HandSpace, up, right, isRight ? key.ElbowR : key.ElbowL);

        var (elbow, wrist, bend) = Bend(pose, shoulder, target, Proportions.UpperArm, Proportions.Forearm, pole);
        var forearm = SafeNormalize(wrist - elbow, -Vector3.UnitY);
        var hand = key.Palm is { } palm ? Direction(palm) : forearm;

        pose[isRight ? Joint.ShoulderR : Joint.ShoulderL] = shoulder;
        pose[isRight ? Joint.ElbowR : Joint.ElbowL] = elbow;
        pose[isRight ? Joint.WristR : Joint.WristL] = wrist;
        pose[isRight ? Joint.HandTipR : Joint.HandTipL] = wrist + (hand * Proportions.Hand);

        // The biceps sits on the inside of the bend, hence the opposite of the elbow direction.
        pose[isRight ? Segment.UpperArmR : Segment.UpperArmL] = new SegmentFrame(SafeNormalize(elbow - shoulder, -Vector3.UnitY), -bend);
        pose[isRight ? Segment.ForearmR : Segment.ForearmL] = new SegmentFrame(forearm, -bend);

        // The front of a hand is its thumb side. A placed hand lies flat with the thumb inwards.
        var inwards = isRight ? -1 : 1;
        var thumb = key.Palm is not null ? right * inwards
            : clip.GripsAcross ? Vector3.UnitZ * (clip.Underhand ? -inwards : inwards)
            : TurnFront(forearm, -bend, hand);
        pose[isRight ? Segment.HandR : Segment.HandL] = new SegmentFrame(hand, thumb);
    }

    private static void SolveLeg(SkeletonPose pose, MotionClip clip, PoseKey key, Vector3 up, Vector3 right, Vector3 pelvis, bool isRight)
    {
        var hip = pelvis + (right * (isRight ? Proportions.HipHalf : -Proportions.HipHalf));
        var target = Place(clip.FootSpace, hip, up, right, isRight ? key.AnkleR : key.AnkleL);
        var pole = Orient(clip.FootSpace, up, right, isRight ? key.KneeR : key.KneeL);

        var (knee, ankle, bend) = Bend(pose, hip, target, Proportions.Thigh, Proportions.Shin, pole);
        var shin = SafeNormalize(ankle - knee, -Vector3.UnitY);
        var foot = Direction(isRight ? key.FootR : key.FootL);

        pose[isRight ? Joint.HipR : Joint.HipL] = hip;
        pose[isRight ? Joint.KneeR : Joint.KneeL] = knee;
        pose[isRight ? Joint.AnkleR : Joint.AnkleL] = ankle;
        pose[isRight ? Joint.ToeR : Joint.ToeL] = ankle + (foot * Proportions.Foot);
        pose[isRight ? Segment.ThighR : Segment.ThighL] = new SegmentFrame(SafeNormalize(knee - hip, -Vector3.UnitY), bend);
        pose[isRight ? Segment.ShinR : Segment.ShinL] = new SegmentFrame(shin, bend);
        pose[isRight ? Segment.FootR : Segment.FootL] = new SegmentFrame(foot, TurnFront(shin, bend, foot));
    }

    private static (Vector3 Middle, Vector3 End, Vector3 Bend) Bend(SkeletonPose pose, Vector3 root, Vector3 target, float first, float second, Vector3 pole)
    {
        var offset = target - root;
        var distance = offset.Length();
        pose.ReachError = MathF.Max(pose.ReachError, distance - (first + second));

        var axis = SafeNormalize(offset, -Vector3.UnitY);
        distance = Math.Clamp(distance, MathF.Abs(first - second) + .001f, first + second - .001f);

        var along = ((first * first) - (second * second) + (distance * distance)) / (2 * distance);
        var height = MathF.Sqrt(MathF.Max(0, (first * first) - (along * along)));
        var bend = SafeNormalize(
            pole - (axis * Vector3.Dot(pole, axis)),
            SafeNormalize(Vector3.Cross(axis, Vector3.UnitZ), Vector3.UnitX));

        return (root + (axis * along) + (bend * height), root + (axis * distance), bend);
    }

    /// <summary>Carries the front of a segment over to the next one along the shortest turn between them.</summary>
    private static Vector3 TurnFront(Vector3 from, Vector3 front, Vector3 to)
    {
        front = SafeNormalize(front - (from * Vector3.Dot(front, from)), Vector3.UnitX);
        var axis = Vector3.Cross(from, to);
        var sin = axis.Length();
        var cos = Vector3.Dot(from, to);
        if (sin < 1e-5f)
        {
            return cos > 0 ? front : -front;
        }

        return Vector3.Transform(front, Quaternion.CreateFromAxisAngle(axis / sin, MathF.Atan2(sin, cos)));
    }

    private static Vector3 Place(EffectorSpace space, Vector3 origin, Vector3 up, Vector3 right, float[] value) =>
        space == EffectorSpace.World ? ToVector(value) : origin + Orient(space, up, right, value);

    private static Vector3 Orient(EffectorSpace space, Vector3 up, Vector3 right, float[] value) =>
        space == EffectorSpace.World
            ? ToVector(value)
            : (up * value[0]) + (Vector3.Cross(up, right) * value[1]) + (right * value[2]);

    private static Vector3 ToVector(float[] value) => new(value[0], value[1], value[2]);

    private static Vector3 Direction(float degrees)
    {
        var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
        return new Vector3(cos, sin, 0);
    }

    private static Vector3 Rotate(Vector3 vector, Vector3 axis, float degrees) =>
        Vector3.Transform(vector, Quaternion.CreateFromAxisAngle(axis, degrees * MathF.PI / 180));

    private static Vector3 SafeNormalize(Vector3 vector, Vector3 fallback) =>
        vector.LengthSquared() > 1e-12f ? Vector3.Normalize(vector) : fallback;
}
