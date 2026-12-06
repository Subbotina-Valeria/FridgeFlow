using System.Text.Json.Serialization;

namespace FridgeFlow.Models;


public class Product : Entity
{
    public Product() { }

    public Product(string name, ProductCategory category, decimal quantity, string unit,
                   DateOnly purchaseDate, DateOnly expirationDate, StorageLocation location,
                   decimal pricePerUnit, string description = "", string icon = "", string imagePath = "")
    {
        Update(name, category, quantity, unit, purchaseDate, expirationDate, location, pricePerUnit, description, icon, imagePath);
    }

    [JsonInclude] public string Name { get; private set; } = "";
    [JsonInclude] public ProductCategory Category { get; private set; }
    [JsonInclude] public decimal Quantity { get; private set; }
    [JsonInclude] public string Unit { get; private set; } = "шт";
    [JsonInclude] public DateOnly PurchaseDate { get; private set; }
    [JsonInclude] public DateOnly ExpirationDate { get; private set; }
    [JsonInclude] public StorageLocation Location { get; private set; }
    [JsonInclude] public decimal PricePerUnit { get; private set; }
    [JsonInclude] public string Description { get; private set; } = "";
    [JsonInclude] public string Icon { get; private set; } = "";
    [JsonInclude] public string ImagePath { get; private set; } = "";

    public void Update(string name, ProductCategory category, decimal quantity, string unit,
                       DateOnly purchaseDate, DateOnly expirationDate, StorageLocation location,
                       decimal pricePerUnit, string description, string icon = "", string imagePath = "")
    {
        if (!Enum.IsDefined(category) || !Enum.IsDefined(location)) throw new ArgumentException("Выберите категорию и место хранения.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Название не может быть пустым.");
        if (quantity <= 0) throw new ArgumentException("Количество должно быть больше нуля.");
        if (string.IsNullOrWhiteSpace(unit)) throw new ArgumentException("Укажите единицу измерения.");
        if (pricePerUnit < 0) throw new ArgumentException("Стоимость не может быть отрицательной.");
        if (expirationDate < purchaseDate) throw new ArgumentException("Срок годности не может быть раньше даты покупки.");


        Name = name.Trim();
        Category = category;
        Quantity = quantity;
        Unit = unit.Trim();
        PurchaseDate = purchaseDate;
        ExpirationDate = expirationDate;
        Location = location;
        PricePerUnit = pricePerUnit;
        Description = description?.Trim() ?? "";
        Icon = icon?.Trim() ?? "";
        ImagePath = imagePath?.Trim() ?? "";
    }

    public void Add(decimal amount)
    {
        if (amount <= 0) throw new ArgumentException("Добавляемое количество должно быть больше нуля.");
        Quantity += amount;
    }

    public void TakeOut(decimal amount)
    {
        if (amount <= 0 || amount > Quantity)
            throw new InvalidOperationException("Нельзя списать больше продукта, чем есть.");
        Quantity -= amount;
    }

    public override string GetTitle() => Name;
}
