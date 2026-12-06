namespace FridgeFlow.Models;

public enum ProductCategory { Vegetables, Fruits, Dairy, Meat, Fish, Grains, Pantry, Bakery, Beverages, Frozen, Sauces, Other }
public enum StorageLocation { Fridge, Freezer, Pantry, Cabinet, Other }
public enum ExpirationStatus { Fresh, Soon, Expired }
public enum RecipeCategory { Breakfast, Lunch, Dinner, Salad, Soup, Dessert, Baking, Snack, Drink, Other }
public enum MealType { Breakfast, Lunch, Dinner, Snack }
public enum OperationType { Product, Recipe, Shopping, Planner, Cooking, Settings }
public enum ShoppingSource { Manual, Recipe, MealPlan }

public static class Labels
{
    public static readonly string[] Categories = { "Овощи", "Фрукты", "Молочные", "Мясо", "Рыба и морепродукты", "Крупы и макароны", "Бакалея", "Хлеб и выпечка", "Напитки", "Заморозка", "Соусы и специи", "Другое" };
    public static readonly string[] Storages = { "Холодильник", "Морозилка", "Кладовая", "Кухонный шкаф", "Другое" };
    public static readonly string[] RecipeCategories = { "Завтрак", "Обед", "Ужин", "Салат", "Суп", "Десерт", "Выпечка", "Перекус", "Напиток", "Другое" };
    public static readonly string[] MealTypes = { "Завтрак", "Обед", "Ужин", "Перекус" };
    public static readonly string[] Sources = { "вручную", "из рецепта", "из меню" };
    public static readonly string[] OperationTypes = { "Продукт", "Рецепт", "Покупки", "Меню", "Готовка", "Настройки" };
    public static readonly string[] Days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
    public static readonly string[] Units = { "шт", "г", "кг", "мл", "л", "пач", "бут", "банка", "зубч", "пучок", "ст.л.", "ч.л." };
}
