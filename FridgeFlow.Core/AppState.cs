using FridgeFlow.Data;
using FridgeFlow.Models;
using FridgeFlow.Services;

namespace FridgeFlow;
public class AppState
{
    public string DataDir { get; }
    public AppSettings Settings { get; }
    public JsonRepository<Product> ProductRepo { get; }
    public JsonRepository<Recipe> RecipeRepo { get; }
    public JsonRepository<ShoppingItem> ShoppingRepo { get; }
    public JsonRepository<ShoppingNoteList> ShoppingListsRepo { get; }
    public JsonRepository<Meal> MealRepo { get; }
    public JsonRepository<CookingRecord> CookingRepo { get; }
    public JsonRepository<OperationRecord> OperationRepo { get; }
    public ExpirationService Expiration { get; }
    public InventoryService Inventory { get; }
    public IRecipeMatcher Matcher { get; }
    public CookingService Cooking { get; }
    public ShoppingService Shopping { get; }
    public MealPlannerService Planner { get; }

    public AppState(string dataDir)
    {
        DataDir = dataDir;
        Directory.CreateDirectory(dataDir);

        Settings = JsonFile.Read(Path.Combine(dataDir, "settings.json"), new AppSettings());
        Settings.ExpirationWarningDays = Math.Clamp(Settings.ExpirationWarningDays, 0, 30);
        var productsPath = Path.Combine(dataDir, "products.json");
        var firstInventory = !File.Exists(productsPath);
        ProductRepo = new JsonRepository<Product>(productsPath);
        if (firstInventory)
        {
            ProductRepo.Items.AddRange(DemoData.Products(DateOnly.FromDateTime(DateTime.Today)));
            ProductRepo.Save();
        }
        RecipeRepo = new JsonRepository<Recipe>(Path.Combine(dataDir, "recipes.json"));
        ShoppingRepo = new JsonRepository<ShoppingItem>(Path.Combine(dataDir, "shopping-list.json"));
        var shoppingNotesPath = Path.Combine(dataDir, "shopping-notes.json");
        var migrateShopping = !File.Exists(shoppingNotesPath);
        ShoppingListsRepo = new JsonRepository<ShoppingNoteList>(shoppingNotesPath);
        if (migrateShopping && ShoppingRepo.Items.Count > 0)
        {
  
            var legacy = new ShoppingNoteList { Name = "Мой список покупок", Content = string.Join(Environment.NewLine, ShoppingRepo.Items.Select(i => $"{(i.IsPurchased ? "[x]" : "[ ]")} {i.Name} — {i.Quantity:0.##} {i.Unit}")) };
            ShoppingListsRepo.Items.Add(legacy); ShoppingListsRepo.Save();
        }
        MealRepo = new JsonRepository<Meal>(Path.Combine(dataDir, "meal-plans.json"));
        CookingRepo = new JsonRepository<CookingRecord>(Path.Combine(dataDir, "cooking-history.json"));
        OperationRepo = new JsonRepository<OperationRecord>(Path.Combine(dataDir, "operation-history.json"));

        Expiration = new ExpirationService(Settings);
        Inventory = new InventoryService(ProductRepo);
        Matcher = new RecipeMatcher(Inventory, Expiration);
        Cooking = new CookingService(Inventory, CookingRepo);
        Shopping = new ShoppingService(ShoppingRepo);
        Planner = new MealPlannerService(MealRepo);

        // Демо-рецепты добавляются только если каталог пуст; пользовательские данные не трогаем.
        var builtInRecipes = DemoData.Recipes();
        if (RecipeRepo.Items.Count == 0)
        {
            RecipeRepo.Items.AddRange(builtInRecipes);
            RecipeRepo.Save();
        }
        else
        {

            var existingNames = RecipeRepo.Items.Where(r => r.IsDemo).Select(r => r.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var missing = builtInRecipes.Where(r => !existingNames.Contains(r.Name)).ToList();
            if (missing.Count > 0) { RecipeRepo.Items.AddRange(missing); RecipeRepo.Save(); }
        }
    }

    public void SaveSettings() => JsonFile.Write(Path.Combine(DataDir, "settings.json"), Settings);

    // Полиморфное получение названия любой сущности предметной области.
    public void Log(OperationType type, string action, Entity entity)
    {
        Log(type, $"{action}: {entity.GetTitle()}");
    }

    public void Log(OperationType type, string description)
    {
        OperationRepo.Items.Add(new OperationRecord { At = DateTime.Now, Type = type, Description = description });
        if (OperationRepo.Items.Count > 500) OperationRepo.Items.RemoveRange(0, OperationRepo.Items.Count - 500);
        OperationRepo.Save();
    }

    public void ResetAll()
    {
        ProductRepo.Items.Clear(); ProductRepo.Save();
        ShoppingRepo.Items.Clear(); ShoppingRepo.Save();
        ShoppingListsRepo.Items.Clear(); ShoppingListsRepo.Save();
        MealRepo.Items.Clear(); MealRepo.Save();
        CookingRepo.Items.Clear(); CookingRepo.Save();
        RecipeRepo.Items.Clear();
        RecipeRepo.Items.AddRange(DemoData.Recipes());
        RecipeRepo.Save();
        OperationRepo.Items.Clear();
        Log(OperationType.Settings, "Все данные очищены, демо-рецепты восстановлены");
    }
}
