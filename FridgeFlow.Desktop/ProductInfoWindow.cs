using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using FridgeFlow.Models;

namespace FridgeFlow;

public sealed class ProductInfoWindow : Window
{
    public string ActionChosen { get; private set; } = "";

    public ProductInfoWindow(Product p)
    {
        Title = p.Name;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        MaxHeight = 700;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = B("#F8F8F0");
        Foreground = B("#25352B");
        FontFamily = new FontFamily("Segoe UI");

        _root.Margin = new Thickness(26);
        Content = _root;

        _root.Children.Add(new TextBlock
        {
            Text = "ИНФОРМАЦИЯ О ПРОДУКТЕ",
            Foreground = B("#245B38"),
            FontSize = 11,
            FontWeight = FontWeights.SemiBold
        });

        var titleRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 7, 0, 14) };
        var visual = new Border { Width = 54, Height = 54, CornerRadius = new CornerRadius(12), Background = B("#E7F0DE"), ClipToBounds = true, Margin = new Thickness(0, 0, 12, 0) };
        if (ImageLoader.TryLoad(p.ImagePath) is { } productBitmap)
        {
            visual.Child = new Image { Source = productBitmap, Stretch = System.Windows.Media.Stretch.UniformToFill };
        }
        else
        {
            visual.Child = new TextBlock { Text = string.IsNullOrWhiteSpace(p.Icon) ? "🥑" : p.Icon, FontSize = 29, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        }
        titleRow.Children.Add(visual);
        titleRow.Children.Add(new TextBlock { Text = p.Name, FontSize = 27, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
        _root.Children.Add(titleRow);

        Add("Категория", Labels.Categories[(int)p.Category]);
        Add("Количество", $"{p.Quantity:0.##} {p.Unit}");
        Add("Дата покупки", p.PurchaseDate.ToString("dd.MM.yyyy"));
        Add("Годен до", p.ExpirationDate.ToString("dd.MM.yyyy"));
        Add("Место хранения", Labels.Storages[(int)p.Location]);
        Add("Цена за единицу", $"{p.PricePerUnit:0.##} ₽");

        if (!string.IsNullOrWhiteSpace(p.Description))
            Add("Описание", p.Description);

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 20, 0, 0)
        };

        var close = Btn("Закрыть", "#E7F0DE");
        close.Click += (_, _) => Close();

        var edit = Btn("Редактировать", "#DDECCF");
        edit.Click += (_, _) =>
        {
            ActionChosen = "edit";
            Close();
        };

        var del = Btn("Удалить продукт", "#FCE9E7");
        del.Click += (_, _) =>
        {
            ActionChosen = "delete";
            Close();
        };

        buttons.Children.Add(close);
        buttons.Children.Add(edit);
        buttons.Children.Add(del);

        _root.Children.Add(buttons);
    }

    private void Add(string label, string value)
    {
        var border = new Border
        {
            Background = B("#FFFFFF"),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(12, 9, 12, 9),
            Margin = new Thickness(0, 0, 0, 7)
        };

        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = label,
            Foreground = B("#758276"),
            FontSize = 11
        });

        stack.Children.Add(new TextBlock
        {
            Text = value,
            Foreground = B("#25352B"),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 3, 0, 0)
        });

        border.Child = stack;
        _root.Children.Add(border);
    }

    private readonly StackPanel _root = new();

    
    
    private Button Btn(string text, string color)
    {
        var button = new Button
        {
            Content = text,
            Background = B(color),
            Foreground = B("#245B38"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(13, 9, 13, 9),
            Margin = new Thickness(0, 0, 7, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };

        bool destructive = text.Contains(
            "Удалить",
            StringComparison.OrdinalIgnoreCase
        );

        if (destructive)
        {
            button.Tag = "Destructive";

            button.Loaded += (_, _) =>
            {
                if (button.Template.FindName("defaultButtonBd", button) is Border border)
                {
                    button.MouseEnter += (_, _) =>
                    {
                        border.Background = B("#F4C7C3");
                    };

                    button.MouseLeave += (_, _) =>
                    {
                        border.Background = B("#FCE9E7");
                    };

                    button.PreviewMouseDown += (_, _) =>
                    {
                        border.Background = B("#E9A9A5");
                    };

                    button.PreviewMouseUp += (_, _) =>
                    {
                        border.Background = B(
                            button.IsMouseOver ? "#F4C7C3" : "#FCE9E7"
                        );
                    };
                }
            };
        }

        return button;
    }



    private static SolidColorBrush B(string color)
    {
        color = color.ToUpperInvariant() switch
        {
            "#111916" => "#F8F8F0",
            "#45D6A0" or "#315747" => "#245B38",
            "#293630" => "#E7F0DE",
            "#793B3B" => "#FCE9E7",
            "#1B2823" => "#FFFFFF",
            "#9EAEA6" => "#758276",
            _ => color
        };
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }
}