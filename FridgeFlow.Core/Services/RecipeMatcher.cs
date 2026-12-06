using FridgeFlow.Models;

namespace FridgeFlow.Services;

public enum MatchMode { AllAvailable = 1, Partial = 2, UseFirst = 3, Quick = 4 }

public class MatchResult
{
    public Recipe Recipe { get; init; }

    public double Percent { get; init; }

    public int Missing { get; init; }

    public int UrgentUsed { get; init; }

    public double Score { get; init; }
    public List<string> Reasons { get; init; } = new();
    public List<string> Shortages { get; init; } = new();
}

public interface IRecipeMatcher
{
    List<MatchResult> Match(IEnumerable<Recipe> recipes, MatchMode mode, int maxMinutes, DateOnly today);
}

/// Подбор рецептов по текущим запасам с учётом сроков годности.
public class RecipeMatcher : IRecipeMatcher
{
    private readonly InventoryService _inv;
    private readonly ExpirationService _exp;

    public RecipeMatcher(InventoryService inv, ExpirationService exp)
    {
        _inv = inv;
        _exp = exp;
    }

    public List<MatchResult> Match(IEnumerable<Recipe> recipes, MatchMode mode, int maxMinutes, DateOnly today)
    {
        var results = new List<MatchResult>();

        foreach (var recipe in recipes)
        {
            if (mode == MatchMode.Quick && recipe.CookingMinutes > maxMinutes) continue;

            List<Ingredient> ingredients;
            try { ingredients = InventoryService.Aggregate(recipe.Ingredients); }
            catch (ArgumentException) { continue; }
            if (ingredients.Count == 0) continue;

            var shortages = new List<string>();
            var urgent = new List<string>();
            int enough = 0;

            foreach (var ing in ingredients)
            {
                var need = UnitConverter.ToBase(ing.Quantity, ing.Unit);
                var have = _inv.Available(ing.ProductName, ing.Unit, today);

                // Ингредиент «есть» только если количество достаточно, а не просто присутствует.
                if (have >= need) enough++;
                else shortages.Add($"{ing.ProductName}: не хватает {UnitConverter.Fmt(UnitConverter.FromBase(need - have, ing.Unit))} {ing.Unit}");

                var earliest = _inv.EarliestExpiry(ing.ProductName, ing.Unit, today);
                if (have > 0 && earliest.HasValue && _exp.IsUrgent(earliest.Value, today))
                    urgent.Add(ing.ProductName);
            }

            int total = ingredients.Count;
            double percent = total == 0 ? 0 : enough * 100.0 / total;

            var reasons = new List<string>();
            if (urgent.Count > 0)
                reasons.Add($"использует продукты, которые скоро испортятся: {string.Join(", ", urgent)}");
            reasons.Add(shortages.Count == 0
                ? "все ингредиенты есть в нужном количестве"
                : $"не хватает ингредиентов: {shortages.Count}");

            results.Add(new MatchResult
            {
                Recipe = recipe,
                Percent = percent,
                Missing = shortages.Count,
                UrgentUsed = urgent.Count,
                Score = percent + 10.0 * urgent.Count,
                Reasons = reasons,
                Shortages = shortages
            });
        }

        IEnumerable<MatchResult> filtered = mode switch
        {
            MatchMode.AllAvailable => results.Where(x => x.Missing == 0),
            MatchMode.Partial => results.Where(x => x.Percent > 0),
            MatchMode.UseFirst => results.Where(x => x.UrgentUsed > 0),
            _ => results.Where(x => x.Percent > 0) // Quick
        };

        return mode == MatchMode.Quick
            ? filtered.OrderBy(x => x.Recipe.CookingMinutes).ThenByDescending(x => x.Percent).ToList()
            : filtered.OrderByDescending(x => x.Score).ThenBy(x => x.Missing).ToList();
    }
}
