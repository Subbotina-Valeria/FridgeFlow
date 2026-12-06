namespace FridgeFlow.Models;

public class ShoppingNoteList : Entity
{
    public string Name { get; set; } = "Новый список";
    public string Content { get; set; } = "";
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
    public override string GetTitle() => Name;
}
