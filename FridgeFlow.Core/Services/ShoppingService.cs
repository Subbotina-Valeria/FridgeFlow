using FridgeFlow.Data;
using FridgeFlow.Models;

namespace FridgeFlow.Services;


public class ShoppingService
{
    private readonly IRepository<ShoppingItem> _repo;

    public ShoppingService(IRepository<ShoppingItem> repo) => _repo = repo;

    public List<ShoppingItem> Items => _repo.Items;

    public void Save() => _repo.Save();


    public ShoppingItem AddOrMerge(string name, ProductCategory category, decimal qty, string unit, decimal price, ShoppingSource source)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название не может быть пустым.");
        if (qty <= 0) throw new ArgumentException("Количество должно быть больше нуля.");

        var existing = _repo.Items.FirstOrDefault(i => !i.IsPurchased
            && InventoryService.SameName(i.Name, name)
            && UnitConverter.Compatible(i.Unit, unit));

        if (existing != null)
        {
            existing.AddQuantity(UnitConverter.FromBase(UnitConverter.ToBase(qty, unit), existing.Unit));
            existing.EstimatedPrice += price;
            return existing;
        }

        var item = new ShoppingItem
        {
            Name = name.Trim(),
            Category = category,
            Quantity = qty,
            Unit = unit,
            EstimatedPrice = price,
            AddedDate = DateOnly.FromDateTime(DateTime.Now),
            Source = source
        };
        _repo.Items.Add(item);
        return item;
    }

    public int AddShortages(IEnumerable<Ingredient> shortages, ShoppingSource source)
    {
        int count = 0;
        foreach (var s in shortages)
        {
            AddOrMerge(s.ProductName, ProductCategory.Other, s.Quantity, s.Unit, 0, source);
            count++;
        }
        Save();
        return count;
    }

    public void Remove(ShoppingItem item)
    {
        _repo.Items.Remove(item);
        Save();
    }

    public int ClearPurchased()
    {
        int removed = _repo.Items.RemoveAll(i => i.IsPurchased);
        Save();
        return removed;
    }

    public decimal EstimatedTotal() => _repo.Items.Where(i => !i.IsPurchased).Sum(i => i.EstimatedPrice);
}
