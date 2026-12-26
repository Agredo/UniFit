namespace UniFit.Models.Equipment;

public enum EquipmentType
{
    /// <summary>A dumbbell with a fixed weight.</summary>
    Dumbbell,

    /// <summary>The empty handle of an adjustable dumbbell.</summary>
    DumbbellHandle,
    Barbell,

    /// <summary>The short angled bar, also called EZ or SZ bar.</summary>
    CurlBar,
    Plate,
    Kettlebell,
    Bench,

    /// <summary>Stands that hold the barbell.</summary>
    Rack,
    PullUpBar,
}

/// <summary>Something the user has at home.</summary>
public sealed class EquipmentItem : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public EquipmentType Type { get; set; }

    /// <summary>Weight of one piece, for bars and handles without plates. 0 for things without a weight.</summary>
    public double Kilograms { get; set; }

    public int Count { get; set; } = 1;
}
