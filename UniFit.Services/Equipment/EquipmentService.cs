using UniFit.Data.Repository;
using UniFit.Models.Equipment;

namespace UniFit.Services.Equipment;

public sealed class EquipmentService(IRepository repository) : IEquipmentService
{
    public async Task<IReadOnlyList<EquipmentItem>> GetItemsAsync() =>
        (await repository.GetAllAsync<EquipmentItem>()).OrderBy(item => item.Type).ThenBy(item => item.Kilograms).ToList();

    public async Task<Inventory> GetInventoryAsync() => new(await GetItemsAsync());

    public async Task AddAsync(EquipmentType type, double kilograms, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        var item = (await GetItemsAsync()).FirstOrDefault(known => known.Type == type && known.Kilograms == kilograms)
            ?? new EquipmentItem { Type = type, Kilograms = kilograms, Count = 0 };
        item.Count += count;
        await repository.SaveAsync(item);
    }

    public Task DeleteAsync(Guid id) => repository.DeleteAsync<EquipmentItem>(id);

    public async Task SetAvailableAsync(EquipmentType type, bool isAvailable)
    {
        var known = (await GetItemsAsync()).Where(item => item.Type == type).ToList();
        if (isAvailable && known.Count == 0)
        {
            await repository.SaveAsync(new EquipmentItem { Type = type });
        }

        if (!isAvailable)
        {
            foreach (var item in known)
            {
                await repository.DeleteAsync<EquipmentItem>(item.Id);
            }
        }
    }
}
