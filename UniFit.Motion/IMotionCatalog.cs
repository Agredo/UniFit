namespace UniFit.Motion;

public interface IMotionCatalog
{
    IReadOnlyList<MotionClip> Clips { get; }
    IReadOnlyList<MuscleShape> MuscleShapes { get; }
    MotionClip? Find(string? id);
}
