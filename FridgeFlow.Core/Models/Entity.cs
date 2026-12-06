namespace FridgeFlow.Models;


public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public abstract string GetTitle();
}
