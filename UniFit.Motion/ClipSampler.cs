namespace UniFit.Motion;

/// <summary>Blends the key poses of a clip.</summary>
public static class ClipSampler
{
    /// <param name="clip">The clip to sample.</param>
    /// <param name="phase">Position in the loop; every full number starts over.</param>
    public static PoseKey Sample(MotionClip clip, float phase)
    {
        if (clip.Keys.Count == 0)
        {
            throw new InvalidOperationException($"Motion clip '{clip.Id}' has no keys.");
        }

        phase -= MathF.Floor(phase);

        for (var i = 0; i < clip.Keys.Count - 1; i++)
        {
            var from = clip.Keys[i];
            var to = clip.Keys[i + 1];
            if (phase < from.T || phase > to.T)
            {
                continue;
            }

            var u = (phase - from.T) / MathF.Max(1e-6f, to.T - from.T);
            return Blend(from, to, u * u * (3 - 2 * u));
        }

        return clip.Keys[^1];
    }

    private static PoseKey Blend(PoseKey a, PoseKey b, float u) => new()
    {
        T = Lerp(a.T, b.T, u),
        Pelvis = Lerp(a.Pelvis, b.Pelvis, u, a.Lift?.Pelvis),
        Spine = Lerp(a.Spine, b.Spine, u, a.Lift?.Spine),
        Head = Lerp(a.Head, b.Head, u),
        Roll = Lerp(a.Roll, b.Roll, u),
        Twist = Lerp(a.Twist, b.Twist, u),
        HandR = Lerp(a.HandR, b.HandR, u, a.Lift?.HandR),
        HandL = Lerp(a.HandL, b.HandL, u, a.Lift?.HandL),
        ElbowR = Lerp(a.ElbowR, b.ElbowR, u),
        ElbowL = Lerp(a.ElbowL, b.ElbowL, u),
        AnkleR = Lerp(a.AnkleR, b.AnkleR, u, a.Lift?.AnkleR),
        AnkleL = Lerp(a.AnkleL, b.AnkleL, u, a.Lift?.AnkleL),
        KneeR = Lerp(a.KneeR, b.KneeR, u),
        KneeL = Lerp(a.KneeL, b.KneeL, u),
        FootR = Lerp(a.FootR, b.FootR, u),
        FootL = Lerp(a.FootL, b.FootL, u),
        Palm = a.Palm is { } pa && b.Palm is { } pb ? Lerp(pa, pb, u) : u < .5f ? a.Palm : b.Palm,
    };

    private static float Lerp(float a, float b, float u) => a + ((b - a) * u);

    private static float[] Lerp(float[] a, float[] b, float u, float[]? lift = null)
    {
        var bulge = 4 * u * (1 - u); // 0 at both keys, 1 halfway.
        var result = new float[a.Length];
        for (var i = 0; i < a.Length; i++)
        {
            result[i] = Lerp(a[i], b[i], u) + (lift is null ? 0 : lift[i] * bulge);
        }

        return result;
    }
}
