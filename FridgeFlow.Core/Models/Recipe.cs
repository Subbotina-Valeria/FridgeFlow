namespace FridgeFlow.Models;
public class Ingredient
{
    public string ProductName { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "шт";
}

public class Recipe : Entity
{
    public string Name { get; set; } = "";
    public RecipeCategory Category { get; set; }
    public string Description { get; set; } = "";
    public string ImagePath { get; set; } = "";
    public int CookingMinutes { get; set; }
    public int Servings { get; set; } = 2;
    public int Difficulty { get; set; } = 1;
    public List<Ingredient> Ingredients { get; set; } = new();
    public List<string> Steps { get; set; } = new();
    public bool IsDemo { get; set; }

    public override string GetTitle() => Name;
}
