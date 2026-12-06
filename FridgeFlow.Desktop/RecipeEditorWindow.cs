using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FridgeFlow.Models;

namespace FridgeFlow;

public sealed class RecipeEditorWindow : Window
{
    private string? _imagePath;
    private readonly TextBox _name = Field();
    private readonly ComboBox _category = new();
    private readonly TextBox _minutes = Field("20");
    private readonly TextBox _servings = Field("2");
    private readonly TextBox _description = Field();
    private readonly TextBox _ingredients = Field();
    private readonly TextBox _steps = Field();

    public Recipe Result { get; private set; }

    private readonly Recipe _source;

    public RecipeEditorWindow(Recipe source = null)
    {
        _source = source;

        Title = source == null ? "Новый рецепт" : "Редактировать рецепт";
        Width = 720;
        Height = 800;
        MinHeight = 650;

        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = B("#111916");
        Foreground = B("#25352B");
        FontFamily = new FontFamily("Segoe UI");

        _category.ItemsSource = Labels.RecipeCategories;
        _category.SelectedIndex = 0;

        if (source != null)
        {
            _name.Text = source.Name;
            _category.SelectedIndex = (int)source.Category;
            _minutes.Text = source.CookingMinutes.ToString();
            _servings.Text = source.Servings.ToString();
            _description.Text = source.Description;

            _ingredients.Text = string.Join(
                Environment.NewLine,
                source.Ingredients.Select(x =>
                    $"{x.ProductName}|{x.Quantity}|{x.Unit}"));

            _steps.Text = string.Join(
                Environment.NewLine,
                source.Steps);
        }

        var body = new StackPanel
        {
            Margin = new Thickness(24)
        };

        body.Children.Add(Header("НАЗВАНИЕ РЕЦЕПТА"));
        body.Children.Add(_name);

        var two = new Grid
        {
            Margin = new Thickness(0, 12, 0, 0)
        };

        two.ColumnDefinitions.Add(new ColumnDefinition());
        two.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(14) });
        two.ColumnDefinitions.Add(new ColumnDefinition());

        var left = new StackPanel();
        left.Children.Add(Header("КАТЕГОРИЯ"));
        left.Children.Add(_category);

        Grid.SetColumn(left, 0);
        two.Children.Add(left);

        var right = new StackPanel();
        right.Children.Add(Header("ВРЕМЯ ПРИГОТОВЛЕНИЯ, МИН."));
        right.Children.Add(_minutes);

        Grid.SetColumn(right, 2);
        two.Children.Add(right);

        body.Children.Add(two);

        body.Children.Add(Header("КОЛИЧЕСТВО ПОРЦИЙ"));
        body.Children.Add(_servings);

        body.Children.Add(Header("ОПИСАНИЕ"));

        _description.Height = 65;
        _description.TextWrapping = TextWrapping.Wrap;
        _description.AcceptsReturn = true;

        body.Children.Add(_description);

        body.Children.Add(Header("ФОТО РЕЦЕПТА"));
        var photoRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var photoStatus = new TextBlock { Text = string.IsNullOrWhiteSpace(_imagePath) ? "Фото не выбрано" : "Фото рецепта добавлено", Foreground = B("#758276"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
        var choosePhoto = new Button { Content = "Выбрать фото…", Background = B("#E7F0DE"), Foreground = B("#245B38"), Padding = new Thickness(12, 7, 12, 7) };
        choosePhoto.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Выберите фото блюда", Filter = "Изображения|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
            if (dialog.ShowDialog(this) == true)
            {
                try
                {
                    var folder = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FridgeFlow", "RecipeImages");
                    System.IO.Directory.CreateDirectory(folder);
                    var target = System.IO.Path.Combine(folder, Guid.NewGuid().ToString("N") + System.IO.Path.GetExtension(dialog.FileName));
                    System.IO.File.Copy(dialog.FileName, target, true);
                    _imagePath = target;
                    photoStatus.Text = "Фото рецепта добавлено";
                }
                catch (Exception ex) { Notice("Не удалось добавить фото: " + ex.Message); }
            }
        };
        var removePhoto = new Button { Content = "Убрать фото", Background = B("#FCE9E7"), Foreground = B("#A74445"), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(8, 0, 0, 0) };
        removePhoto.Click += (_, _) => { _imagePath = ""; photoStatus.Text = "Фото не выбрано"; };
        photoRow.Children.Add(photoStatus); photoRow.Children.Add(choosePhoto); photoRow.Children.Add(removePhoto);
        body.Children.Add(photoRow);

        body.Children.Add(
            Header("ИНГРЕДИЕНТЫ — одна строка: Название|Количество|Единица"));

        _ingredients.Height = 115;
        _ingredients.AcceptsReturn = true;
        _ingredients.TextWrapping = TextWrapping.Wrap;

        body.Children.Add(_ingredients);

        body.Children.Add(
            Header("ШАГИ ПРИГОТОВЛЕНИЯ — каждый шаг с новой строки"));

        _steps.Height = 145;
        _steps.AcceptsReturn = true;
        _steps.TextWrapping = TextWrapping.Wrap;

        body.Children.Add(_steps);

        var save = new Button
        {
            Content = "Сохранить рецепт",
            Background = B("#A5CC85"),
            Foreground = B("#245B38"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(18, 11, 18, 11),
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 16, 12, 0)
        };

        var cancel = new Button
        {
            Content = "Отмена",
            Background = B("#293630"),
            Foreground = B("#245B38"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(18, 11, 18, 11),
            Margin = new Thickness(12, 16, 0, 0)
        };

        save.Click += Save;
        cancel.Click += (_, _) => Close();

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        buttons.Children.Add(cancel);
        buttons.Children.Add(save);

        body.Children.Add(buttons);

        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = body
        };
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_name.Text)
            || !int.TryParse(_minutes.Text, out var mins)
            || mins < 1
            || !int.TryParse(_servings.Text, out var serves)
            || serves < 1)
        {
            Notice("Проверьте название, время и количество порций.");
            return;
        }

        try
        {
            var ingredients = new List<Ingredient>();

            foreach (var line in _ingredients.Text.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Split('|');

                if (parts.Length != 3
                    || !decimal.TryParse(parts[1], out var quantity)
                    || quantity <= 0
                    || string.IsNullOrWhiteSpace(parts[0])
                    || string.IsNullOrWhiteSpace(parts[2]))
                {
                    throw new Exception(
                        $"Неверная строка ингредиента: {line}");
                }

                ingredients.Add(new Ingredient
                {
                    ProductName = parts[0].Trim(),
                    Quantity = quantity,
                    Unit = parts[2].Trim()
                });
            }

            if (ingredients.Count == 0)
                throw new ArgumentException("Добавьте хотя бы один ингредиент.");
            if (_category.SelectedIndex < 0)
                throw new ArgumentException("Выберите категорию рецепта.");
            Result = _source ?? new Recipe();

            Result.Name = _name.Text.Trim();
            Result.Category = (RecipeCategory)_category.SelectedIndex;
            Result.CookingMinutes = mins;
            Result.Servings = serves;
            Result.Description = _description.Text.Trim();
            Result.ImagePath = _imagePath;
            Result.Ingredients = ingredients;

            Result.Steps = _steps.Text.Split(
                new[] { "\r\n", "\n" },
                StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .ToList();

            Result.IsDemo = false;

            DialogResult = true;
        }
        catch (Exception ex)
        {
            Notice(ex.Message);
        }
    }

    private void Notice(string message)
    {
        new AppNoticeWindow(
            "Не удалось сохранить рецепт",
            message,
            "!")
        {
            Owner = this
        }.ShowDialog();
    }

    private static TextBox Field(string text = "")
    {
        return new TextBox
        {
            Text = text,
            Background = B("#1B2823"),
            Foreground = B("#25352B"),
            CaretBrush = B("#245B38"),
            BorderBrush = B("#40594D"),
            Padding = new Thickness(10, 8, 10, 8),
            FontSize = 14
        };
    }

    private static TextBlock Header(string text)
    {
        return new TextBlock
        {
            Text = text,
            Foreground = B("#B8C8C0"),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 13, 0, 6)
        };
    }

    private static SolidColorBrush B(string color)
    {
        color = color.ToUpperInvariant() switch
        {
            "#111916" or "#1B2823" or "#1B2924" => "#F8F8F0",
            "#293630" => "#E7F0DE",
            "#45D6A0" => "#245B38",
            "#08130F" => "#FFFFFF",
            "#40594D" => "#E5EADF",
            "#B8C8C0" => "#758276",
            _ => color
        };
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }
}