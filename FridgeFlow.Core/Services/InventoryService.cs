using FridgeFlow.Data;
using FridgeFlow.Models;

namespace FridgeFlow.Services;

/// Запасы: добавление партий, наличие в базовых единицах, списание по принципу FEFO (сначала ближайший срок).
public class InventoryService
{
    private readonly IRepository<Product> _repo;

    public InventoryService(IRepository<Product> repo) => _repo = repo;

    public List<Product> Items => _repo.Items;

    public void Save() => _repo.Save();

    public static bool SameName(string a, string b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    /// Добавляет партию. Если такая же партия (имя, срок, место, совместимая единица) уже есть — объединяет.
    public string Add(Product product)
    {
        var same = _repo.Items.FirstOrDefault(x => SameName(x.Name, product.Name)
            && x.ExpirationDate == product.ExpirationDate
            && x.Location == product.Location
            && UnitConverter.Compatible(x.Unit, product.Unit));

        if (same != null)
        {
            same.Add(UnitConverter.FromBase(UnitConverter.ToBase(product.Quantity, product.Unit), same.Unit));
            Save();
            return $"Такая партия уже есть: количество «{product.Name}» увеличено.";
        }

        _repo.Items.Add(product);
        Save();
        return $"Продукт «{product.Name}» добавлен.";
    }

    public void Remove(Product product)
    {
        _repo.Items.Remove(product);
        Save();
    }

    /// Суммарное наличие продукта в базовых единицах (г, мл, шт).
    public decimal Available(string name, string unit, DateOnly today)
    {
        var baseUnit = UnitConverter.Info(unit).BaseUnit;
        return _repo.Items
            .Where(p => p.ExpirationDate >= today && p.Quantity > 0 && SameName(p.Name, name) && UnitConverter.Info(p.Unit).BaseUnit == baseUnit)
            .Sum(p => UnitConverter.ToBase(p.Quantity, p.Unit));
    }

    public DateOnly? EarliestExpiry(string name, string unit, DateOnly today)
    {
        var baseUnit = UnitConverter.Info(unit).BaseUnit;
        var batches = _repo.Items
            .Where(p => p.ExpirationDate >= today && p.Quantity > 0 && SameName(p.Name, name) && UnitConverter.Info(p.Unit).BaseUnit == baseUnit)
            .ToList();
        if (batches.Count == 0) return null;
        return batches.Min(p => p.ExpirationDate);
    }

    /// Списание без сохранения (сохраняет вызывающий код). Предварительная проверка — на стороне вызывающего.
    public void Consume(string name, string unit, decimal amount, DateOnly today)
    {
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        var remaining = UnitConverter.ToBase(amount, unit);
        if (Available(name, unit, today) < remaining)
            throw new InvalidOperationException($"Недостаточно продукта «{name}».");

        var baseUnit = UnitConverter.Info(unit).BaseUnit;
        var batches = _repo.Items
            .Where(p => p.ExpirationDate >= today && p.Quantity > 0 && SameName(p.Name, name) && UnitConverter.Info(p.Unit).BaseUnit == baseUnit)
            .OrderBy(p => p.ExpirationDate)   // FEFO: сначала продукты с ближайшим сроком
            .ToList();

        foreach (var batch in batches)
        {
            if (remaining <= 0) break;
            var batchBase = UnitConverter.ToBase(batch.Quantity, batch.Unit);
            var take = Math.Min(batchBase, remaining);
            batch.TakeOut(UnitConverter.FromBase(take, batch.Unit));
            remaining -= take;
        }
        _repo.Items.RemoveAll(p => p.Quantity <= 0);
    }

    /// Объединяет одинаковые продукты (одно название, совместимая единица) и суммирует количество.
    public static List<Ingredient> Aggregate(IEnumerable<Ingredient> needs)
    {
        ArgumentNullException.ThrowIfNull(needs);
        var items = needs.ToList();
        if (items.Any(n => n == null || string.IsNullOrWhiteSpace(n.ProductName)
            || string.IsNullOrWhiteSpace(n.Unit) || n.Quantity <= 0))
            throw new ArgumentException("Укажите название, единицу и положительное количество каждого ингредиента.");
        return items.GroupBy(n => (n.ProductName.Trim().ToLowerInvariant(), UnitConverter.Info(n.Unit).BaseUnit))
             .Select(g => new Ingredient
             {
                 ProductName = g.First().ProductName,
                 Unit = g.First().Unit,
                 Quantity = UnitConverter.FromBase(g.Sum(x => UnitConverter.ToBase(x.Quantity, x.Unit)), g.First().Unit)
             })
             .ToList();
    }

    /// Недостающее количество для списка потребностей (только нехватка, не полная потребность).
    public List<Ingredient> Shortfall(IEnumerable<Ingredient> needs, DateOnly today)
    {
        var result = new List<Ingredient>();
        foreach (var n in Aggregate(needs))
        {
            var need = UnitConverter.ToBase(n.Quantity, n.Unit);
            var have = Available(n.ProductName, n.Unit, today);
            if (need > have)
                result.Add(new Ingredient
                {
                    ProductName = n.ProductName,
                    Unit = n.Unit,
                    Quantity = UnitConverter.FromBase(need - have, n.Unit)
                });
        }
        return result;
    }
}
