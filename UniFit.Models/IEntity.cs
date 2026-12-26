namespace UniFit.Models;

/// <summary>Everything the database stores has a stable id.</summary>
public interface IEntity
{
    Guid Id { get; set; }
}
