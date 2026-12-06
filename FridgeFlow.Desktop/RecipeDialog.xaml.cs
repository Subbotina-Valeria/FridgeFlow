using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using FridgeFlow.Models;
using FridgeFlow.Services;

namespace FridgeFlow;

public partial class RecipeDialog : Window
{

    public bool ShouldCook { get; private set; }

    public RecipeDialog(Recipe recipe, MatchResult match)
    {
        InitializeComponent();
        RecipeTitle.Text = recipe.Name;
        if (ImageLoader.TryLoad(recipe.ImagePath) is { } recipeBitmap)
        {
            RecipeImage.Source = recipeBitmap;
            RecipeImage.Visibility = Visibility.Visible;
        }
        TimeLabel.Text = $"◷  {recipe.CookingMinutes} мин.   ·   {recipe.Servings} порц.";
        MatchLabel.Text = $"Совпадение ингредиентов: {match?.Percent ?? 0:0}%";
        DescriptionText.Text = string.IsNullOrWhiteSpace(recipe.Description) ? "Для этого блюда пока нет описания." : recipe.Description;

        foreach (var ingredient in recipe.Ingredients)
        {
            var row = new Border { Background = new SolidColorBrush(Color.FromRgb(231, 240, 222)), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(0, 0, 0, 6) };
            row.Child = new Grid();
            var grid = (Grid)row.Child;
            grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.Children.Add(new TextBlock { Text = ingredient.ProductName, Foreground = new SolidColorBrush(Color.FromRgb(37, 53, 43)), FontSize = 14, VerticalAlignment = VerticalAlignment.Center });
            var amount = new TextBlock { Text = $"{ingredient.Quantity:0.##} {ingredient.Unit}", Foreground = new SolidColorBrush(Color.FromRgb(36, 91, 56)), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(amount, 1); grid.Children.Add(amount); IngredientsList.Items.Add(row);
        }
        for (int i = 0; i < recipe.Steps.Count; i++)
        {
            var line = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(34) }); line.ColumnDefinitions.Add(new ColumnDefinition());
            line.Children.Add(new Border { Width = 27, Height = 27, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Color.FromRgb(165, 204, 133)), Child = new TextBlock { Text = (i + 1).ToString(), Foreground = new SolidColorBrush(Color.FromRgb(37, 53, 43)), FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
            var step = new TextBlock { Text = recipe.Steps[i], Foreground = new SolidColorBrush(Color.FromRgb(117, 130, 118)), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, FontSize = 14 };
            Grid.SetColumn(step, 1); line.Children.Add(step); StepsList.Items.Add(line);
        }
    }

    private void Cook_Click(object sender, RoutedEventArgs e) { ShouldCook = true; DialogResult = true; }
    private void Cancel_Click(object sender, RoutedEventArgs e) { ShouldCook = false; DialogResult = false; }
}
