namespace FridgeFlow.Models;

public class Meal : Entity
{
    public DateOnly Date { get; set; }
    public MealType MealType { get; set; }
    public Guid RecipeId { get; set; }

    public override string GetTitle() => $"{Date:dd.MM} {Labels.MealTypes[(int)MealType]}";
}

public class CookingRecord : Entity
{
    public Guid RecipeId { get; set; }
    public string RecipeName { get; set; } = "";
    public DateTime CookedAt { get; set; }

    public override string GetTitle() => RecipeName;
}

public class OperationRecord : Entity
{
    public DateTime At { get; set; }
    public OperationType Type { get; set; }
    public string Description { get; set; } = "";

    public override string GetTitle() => Description;
}
