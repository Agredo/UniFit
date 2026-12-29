using UniFit.Models;

namespace UniFit.Data.Repository;

/// <summary>When an entity was last changed or deleted. The repository keeps this by itself, for syncing with other devices.</summary>
public sealed class EntityChange
{
    /// <summary>The id of the entity.</summary>
    public Guid Id { get; set; }

    /// <summary>The name of the entity's type.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Unix time in milliseconds. Always higher than the one before, also when the clock was set back.</summary>
    public long ChangedAt { get; set; }

    public bool IsDeleted { get; set; }
}

/// <summary>Everything in the database at one moment. Entities from before there was syncing have no change.</summary>
public sealed record RepositorySnapshot(IReadOnlyList<IEntity> Entities, IReadOnlyList<EntityChange> Changes);
