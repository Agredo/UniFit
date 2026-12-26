using UniFit.Models.Equipment;

namespace UniFit.Services.Equipment;

public interface IEquipmentService
{
    /// <summary>Everything the user entered, sorted by type and weight.</summary>
    Task<IReadOnlyList<EquipmentItem>> GetItemsAsync();

    Task<Inventory> GetInventoryAsync();

    /// <summary>Adds pieces. The same type and weight is counted together.</summary>
    Task AddAsync(EquipmentType type, double kilograms, int count);

    Task DeleteAsync(Guid id);

    /// <summary>For things that are either there or not: bench, rack and pull-up bar.</summary>
    Task SetAvailableAsync(EquipmentType type, bool isAvailable);
}
