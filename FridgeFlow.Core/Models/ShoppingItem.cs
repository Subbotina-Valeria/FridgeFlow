namespace FridgeFlow.Models;

public class ShoppingItem : Entity
{
    public string Name { get; set; } = "";
    public ProductCategory Category { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "шт";
    public decimal EstimatedPrice { get; set; }
    public bool IsPurchased { get; set; }
    public DateOnly AddedDate { get; set; }
    public ShoppingSource Source { get; set; }

    public void AddQuantity(decimal amount) => Quantity += amount;

    public override string GetTitle() => Name;
}
