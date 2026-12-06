using FridgeFlow.Data;
using FridgeFlow.Models;

namespace FridgeFlow.Services;

public class CookingService
{
    private readonly InventoryService _inv;
    private readonly IRepository<CookingRecord> _history;

    public CookingService(InventoryService inv, IRepository<CookingRecord> history)
    {
        _inv = inv;
        _history = history;
    }

    public List<string> Problems(Recipe recipe, DateOnly? date = null)
    {
        var ingredients = InventoryService.Aggregate(recipe.Ingredients);
        if (ingredients.Count == 0) return new List<string> { "В рецепте нет ингредиентов." };
        return _inv.Shortfall(ingredients, date ?? DateOnly.FromDateTime(DateTime.Today))
            .Select(s => $"{s.ProductName}: не хватает {UnitConverter.Fmt(s.Quantity)} {s.Unit}")
            .ToList();
    }

    public void Cook(Recipe recipe, DateOnly? date = null)
    {
        var today = date ?? DateOnly.FromDateTime(DateTime.Today);
        if (Problems(recipe, today).Count > 0)
            throw new InvalidOperationException("Не хватает продуктов. Списание не выполнено.");

        foreach (var ing in InventoryService.Aggregate(recipe.Ingredients))
            _inv.Consume(ing.ProductName, ing.Unit, ing.Quantity, today);
        _inv.Save();

        _history.Items.Add(new CookingRecord { RecipeId = recipe.Id, RecipeName = recipe.Name, CookedAt = DateTime.Now });
        _history.Save();
    }
}
