using FridgeFlow;
using FridgeFlow.Data;
using FridgeFlow.Models;
using FridgeFlow.Services;

var today = new DateOnly(2026, 12, 6);
Product Batch(decimal qty, string unit = "г", int days = 2) =>
    new("Молоко", ProductCategory.Dairy, qty, unit, today.AddDays(-3), today.AddDays(days), StorageLocation.Fridge, 0);
Ingredient Need(decimal qty, string unit = "г", string name = "Молоко") => new() { ProductName = name, Quantity = qty, Unit = unit };
Recipe Dish(params Ingredient[] ingredients) => new() { Name = "Test recipe", CookingMinutes = 10, Ingredients = ingredients.ToList() };
InventoryService Inventory(params Product[] products) => new(new MemoryRepo<Product>(products));
RecipeMatcher Matcher(InventoryService inv) => new(inv, new ExpirationService(new AppSettings()));
void Assert(bool ok, string message = "Assertion failed") { if (!ok) throw new Exception(message); }
void Throws<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new Exception($"Expected {typeof(T).Name}"); }
void Temp(Action<string> run)
{
    var path = Path.Combine(Path.GetTempPath(), "FridgeFlow-tests-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(path);
    try { run(path); } finally { Directory.Delete(path, true); }
}
var tests = new (string Name, Action Run)[]
{
    ("Unit conversion and incompatible dimensions", () => {
        Assert(UnitConverter.ToBase(1.5m, "кг") == 1500m);
        Assert(UnitConverter.FromBase(750m, "л") == .75m);
        Assert(!UnitConverter.Compatible("г", "мл"));
    }),
    ("Expiration boundaries", () => {
        var exp = new ExpirationService(new AppSettings());
        Assert(exp.StatusOf(Batch(1, days: -1), today) == ExpirationStatus.Expired);
        Assert(exp.StatusOf(Batch(1, days: 0), today) == ExpirationStatus.Soon);
        Assert(exp.StatusOf(Batch(1, days: 4), today) == ExpirationStatus.Fresh);
        Assert(!exp.IsUrgent(today.AddDays(-1), today));
    }),
    ("Expired stock is excluded", () => {
        var inv = Inventory(Batch(500, days: -1), Batch(100));
        Assert(inv.Available(" молоко ", "г", today) == 100);
        Assert(inv.EarliestExpiry("Молоко", "г", today) == today.AddDays(2));
    }),
    ("Merge compatible batches", () => {
        var inv = Inventory(Batch(500)); inv.Add(Batch(.5m, "кг"));
        Assert(inv.Items.Count == 1 && inv.Items[0].Quantity == 1000);
    }),
    ("FEFO consumes the earliest unexpired stock", () => {
        var old = Batch(500, days: -1); var soon = Batch(100, days: 0); var fresh = Batch(300, days: 8);
        var inv = Inventory(old, fresh, soon);
        inv.Consume("Молоко", "г", 150, today);
        Assert(old.Quantity == 500 && !inv.Items.Contains(soon) && fresh.Quantity == 250);
    }),
    ("Insufficient stock is not consumed", () => {
        var inv = Inventory(Batch(100));
        Throws<InvalidOperationException>(() => inv.Consume("Молоко", "г", 200, today));
        Assert(inv.Items[0].Quantity == 100);
    }),
    ("Duplicate ingredients use aggregate demand", () => {
        var inv = Inventory(Batch(100));
        var dish = Dish(Need(60), Need(.06m, "кг"));
        Assert(Matcher(inv).Match(new[]{dish}, MatchMode.AllAvailable, 30, today).Count == 0);
        Assert(inv.Shortfall(dish.Ingredients, today).Single().Quantity == 20);
    }),
    ("Empty or invalid recipes cannot match", () => {
        var inv = Inventory(Batch(100));
        Assert(Matcher(inv).Match(new[]{Dish(), Dish(Need(-1)), Dish(Need(1, name: ""))}, MatchMode.AllAvailable, 30, today).Count == 0);
    }),
    ("Quick and urgent match modes", () => {
        var inv = Inventory(Batch(100, days: 1)); var dish = Dish(Need(60));
        Assert(Matcher(inv).Match(new[]{dish}, MatchMode.Quick, 5, today).Count == 0);
        Assert(Matcher(inv).Match(new[]{dish}, MatchMode.UseFirst, 30, today).Single().Percent == 100);
    }),
    ("Cooking rejects shortage before any deduction", () => {
        var inv = Inventory(Batch(100)); var history = new MemoryRepo<CookingRecord>(); var cooking = new CookingService(inv, history);
        Throws<InvalidOperationException>(() => cooking.Cook(Dish(Need(50), Need(1, name: "Яйца")), today));
        Assert(inv.Items[0].Quantity == 100 && history.Items.Count == 0);
    }),
    ("Cooking records successful deduction", () => {
        var inv = Inventory(Batch(100)); var history = new MemoryRepo<CookingRecord>();
        new CookingService(inv, history).Cook(Dish(Need(30), Need(20)), today);
        Assert(inv.Items[0].Quantity == 50 && history.Items.Count == 1);
    }),
    ("Product model validates quantities", () => {
        Throws<ArgumentException>(() => Batch(0));
        Throws<InvalidOperationException>(() => Batch(1).TakeOut(2));
    }),
    ("JSON repository round trip", () => Temp(path => {
        var file = Path.Combine(path, "products.json"); var repo = new JsonRepository<Product>(file);
        repo.Items.Add(Batch(123)); repo.Save(); var read = new JsonRepository<Product>(file).Items.Single();
        Assert(read.Quantity == 123 && read.ExpirationDate == today.AddDays(2));
        Assert(!Directory.GetFiles(path, "*.tmp").Any());
    })),
    ("Corrupt JSON is backed up", () => Temp(path => {
        var file = Path.Combine(path, "products.json"); File.WriteAllText(file, "{broken"); JsonFile.Warnings.Clear();
        Assert(new JsonRepository<Product>(file).Items.Count == 0);
        Assert(File.ReadAllText(file) == "{broken" && Directory.GetFiles(path, "*.bak").Length == 1 && JsonFile.Warnings.Count == 1);
    })),
    ("First run seeds data once", () => Temp(path => {
        var app = new AppState(path); Assert(app.ProductRepo.Items.Count > 0 && app.RecipeRepo.Items.Count > 0);
        var count = app.RecipeRepo.Items.Count; app.ProductRepo.Items.Clear(); app.ProductRepo.Save();
        var reopened = new AppState(path); Assert(reopened.ProductRepo.Items.Count == 0 && reopened.RecipeRepo.Items.Count == count);
    })),
    ("Legacy shopping notes are migrated only once", () => Temp(path => {
        var repo = new JsonRepository<ShoppingItem>(Path.Combine(path, "shopping-list.json"));
        repo.Items.Add(new ShoppingItem { Name = "Молоко", Quantity = 1, Unit = "л" }); repo.Save();
        var app = new AppState(path); Assert(app.ShoppingListsRepo.Items.Count == 1);
        app.ShoppingListsRepo.Items.Clear(); app.ShoppingListsRepo.Save();
        Assert(new AppState(path).ShoppingListsRepo.Items.Count == 0);
    })),
    ("Polymorphic entity title", () => {
        Entity entity = Batch(100); Assert(entity.GetTitle() == "Молоко");
        entity = Dish(Need(1)); Assert(entity.GetTitle() == "Test recipe");
    })
};
var failed = 0;
foreach (var test in tests)
{
    try { test.Run(); Console.WriteLine($"PASS {test.Name}"); }
    catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {test.Name}: {ex.Message}"); }
}
Console.WriteLine($"{tests.Length - failed}/{tests.Length} passed");
return failed == 0 ? 0 : 1;

sealed class MemoryRepo<T> : IRepository<T> where T : Entity
{
    public List<T> Items { get; }
    public MemoryRepo(params T[] items) => Items = items.ToList();
    public void Save() { }
}
