using FridgeFlow.Data;
using FridgeFlow.Models;

namespace FridgeFlow.Services;


public class MealPlannerService
{
    private readonly IRepository<Meal> _repo;

    public MealPlannerService(IRepository<Meal> repo) => _repo = repo;
    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public List<Meal> ForWeek(DateOnly start) =>
        _repo.Items
             .Where(m => m.Date >= start && m.Date < start.AddDays(7))
             .OrderBy(m => m.Date).ThenBy(m => m.MealType)
             .ToList();

    /// Назначает блюдо на день и приём пищи; прежнее блюдо в этом слоте заменяется.
    public void Set(DateOnly date, MealType type, Guid recipeId)
    {
        _repo.Items.RemoveAll(m => m.Date == date && m.MealType == type);
        _repo.Items.Add(new Meal { Date = date, MealType = type, RecipeId = recipeId });
        _repo.Save();
    }

    public void Remove(Meal meal)
    {
        _repo.Items.Remove(meal);
        _repo.Save();
    }

    public List<Ingredient> IngredientsForWeek(DateOnly start, IEnumerable<Recipe> recipes)
    {
        var byId = recipes.ToDictionary(r => r.Id);
        var needs = new List<Ingredient>();
        foreach (var meal in ForWeek(start))
            if (byId.TryGetValue(meal.RecipeId, out var recipe))
                needs.AddRange(recipe.Ingredients);
        return needs;
    }
}
