using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FridgeFlow.Models;
using FridgeFlow.Services;

namespace FridgeFlow;

public partial class MainWindow : Window
{
    private readonly AppState _app;
    private string _currentPage = "Главная";
    private static bool _lightTheme = true;
    private Guid? _selectedShoppingListId;

    private static Brush Green = Brush("#45D6A0");
    private static Brush Mint = Brush("#B5E8D5");
    private static Brush Muted = Brush("#63766C");
    private static Brush Panel = Brush("#FFFFFF");
    private static Brush Panel2 = Brush("#EAF1ED");

    public MainWindow()
    {
        InitializeComponent();

        var dataDir = Environment.GetEnvironmentVariable("FRIDGEFLOW_DATA_DIR");
        if (string.IsNullOrWhiteSpace(dataDir))
            dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FridgeFlow", "Data");
        FridgeFlow.Data.JsonFile.Warnings.Clear();

        _app = new AppState(dataDir);
        _lightTheme = true;
        ApplyTheme();

        UpdateClock();

        var clock = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        clock.Tick += (_, _) => UpdateClock();
        clock.Start();

        Closed += (_, _) => clock.Stop();

        Loaded += (_, _) =>
        {
            ShowPage("Главная");
            if (FridgeFlow.Data.JsonFile.Warnings.Count > 0)
                new AppNoticeWindow("Проверьте файлы данных", string.Join(Environment.NewLine, FridgeFlow.Data.JsonFile.Warnings), "!") { Owner = this }.ShowDialog();
        };
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;

        DateText.Text = now.ToString(
            "dd MMMM yyyy г.",
            new CultureInfo("ru-RU"));

        TimeText.Text = now.ToString("HH:mm:ss");
    }

    private static SolidColorBrush Brush(string color)
    {
        color = color.ToUpperInvariant() switch
        {
            "#0B1210" or "#0D1512" or "#101916" or "#101A16" or "#111916" or "#121D18" or "#141E1B" or "#17211D" or "#17251F" => "#F8F8F0",
            "#18231F" or "#1B2924" or "#202C27" or "#203A30" or "#26352F" => "#FFFFFF",
            "#263B33" or "#315747" or "#29483B" or "#354B40" or "#3B5549" => "#DDECCF",
            "#F1F4F2" or "#E2EAE5" or "#DDE7E1" or "#EAF1ED" => "#25352B",
            "#A5B3AD" or "#A8C0B3" or "#9DB5A8" or "#829B8F" or "#63766C" => "#758276",
            "#435A50" or "#34483F" or "#405B4E" => "#E5EADF",
            "#713B3B" or "#A64B4B" => "#FCE9E7",
            "#45D6A0" or "#65DDB0" or "#71DDB6" or "#B5E8D5" => "#A5CC85",
            "#F3F6F4" => "#F8F8F0",
            "#20332B" => "#25352B",
            "#F4C451" => "#F5A044",
            "#F06A68" => "#E76F70",
            "#72CDE8" => "#7BAF8A",
            "#C38AF0" or "#A8F5D1" or "#54E8A3" => "#A5CC85",
            _ => color
        };
        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    private void ApplyTheme()
    {
        _lightTheme = true;
        Panel = Brush("#FFFFFF");
        Panel2 = Brush("#E7F0DE");
        Muted = Brush("#758276");
        Background = Brush("#F8F8F0");
        Foreground = Brush("#25352B");
        if (PageHost != null) PageHost.Background = Brush("#F8F8F0");
        App.Current.Resources["BgBrush"] = Brush("#F8F8F0");
        App.Current.Resources["PanelBrush"] = Brush("#FFFFFF");
        App.Current.Resources["PanelLightBrush"] = Brush("#E7F0DE");
        App.Current.Resources["TextBrush"] = Brush("#25352B");
        App.Current.Resources["MutedBrush"] = Brush("#758276");
        App.Current.Resources["GreenBrush"] = Brush("#245B38");
        App.Current.Resources["MintBrush"] = Brush("#A5CC85");
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string page)
            ShowPage(page);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ShowPage(string page, Product openProduct = null)
    {
        _currentPage = page;

        PageTitle.Text = page == "Главная"
            ? "Добро пожаловать в FridgeFlow!"
            : page;

        PageSubtitle.Text = page == "Главная"
            ? "Ваш надёжный помощник на кухне ♡"
            : "Всё необходимое для удобного управления кухней";

        foreach (var button in FindVisualChildren<Button>(NavigationPanel))
        {
            button.Background = Equals(button.Tag, page)
                ? Brush("#315747")
                : Brushes.Transparent;
        }

        PageHost.Content = page switch
        {
            "Главная" => BuildDashboard(),
            "Мои продукты" => BuildKitchen(),
            "Сроки годности" => BuildExpiration(),
            "База рецептов" => BuildRecipes(true),
            "Мои рецепты" => BuildRecipes(false),
            "Списки покупок" => BuildShoppingNotes(),
            "История действий" => BuildHistory(),
            "Настройки" => BuildSettings(),
            _ => BuildDashboard()
        };

        if (page == "Сроки годности" && openProduct != null)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_app.Inventory.Items.Contains(openProduct))
                    OpenProductInfo(openProduct);
            }), DispatcherPriority.Loaded);
        }
    }

    private UIElement BuildDashboard()
    {
        var root = Stack(18);

        var today = DateOnly.FromDateTime(DateTime.Today);
        var products = _app.Inventory.Items;

        var soon = products.Count(p =>
            _app.Expiration.StatusOf(p, today) == ExpirationStatus.Soon);

        var expired = products.Count(p =>
            _app.Expiration.StatusOf(p, today) == ExpirationStatus.Expired);

        var stats = new UniformGrid
        {
            Columns = 5,
            Margin = new Thickness(0, 0, 0, 22)
        };

        stats.Children.Add(StatCard(
            "▣", "Всего продуктов", products.Count.ToString(), "#45D6A0", () => ShowPage("Мои продукты")));

        stats.Children.Add(StatCard(
            "◷", "Скоро испортятся", soon.ToString(), "#F4C451", () => ShowPage("Сроки годности")));

        stats.Children.Add(StatCard(
            "✕", "Просрочено", expired.ToString(), "#F06A68", () => ShowPage("Сроки годности")));

        stats.Children.Add(StatCard(
            "♨", "Рецептов в базе",
            _app.RecipeRepo.Items.Count(r => r.IsDemo).ToString(),
            "#72CDE8", () => ShowPage("База рецептов")));

        stats.Children.Add(StatCard(
            "☷", "Списков покупок",
            _app.ShoppingListsRepo.Items.Count.ToString(),
            "#C38AF0", () => ShowPage("Списки покупок")));

        root.Children.Add(stats);

        var columns = new Grid();

        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition());

        var attention = new StackPanel();

        attention.Children.Add(
            SectionTitle("⚠  Требуют внимания", "#F4C451"));

        var urgent = products
            .Where(p => _app.Expiration.StatusOf(p, today) != ExpirationStatus.Fresh)
            .OrderBy(p => p.ExpirationDate)
            .Take(6)
            .ToList();

        if (urgent.Count == 0)
        {
            attention.Children.Add(
                Body("Пока всё в порядке — продуктов с близким сроком годности нет."));
        }

        foreach (var product in urgent)
        {
            int days = _app.Expiration.DaysLeft(
                product.ExpirationDate, today);

            string status = days < 0
                ? $"просрочен на {Math.Abs(days)} дн."
                : days == 0
                    ? "истекает сегодня"
                    : $"осталось {days} дн.";

            var item = InlineRow(
                ProductIconVisual(product, 28),
                product.Name,
                status,
                days < 0 ? "#F06A68" : "#F4C451");

            var click = new Button
            {
                Content = item,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };

            click.Click += (_, _) =>
                ShowPage("Сроки годности", product);

            attention.Children.Add(click);
        }

        var left = Card(
            attention,
            18,
            new Thickness(18),
            new Thickness(0, 0, 8, 0));

        Grid.SetColumn(left, 0);
        columns.Children.Add(left);

        var recommend = _app.Matcher.Match(
            _app.RecipeRepo.Items,
            MatchMode.AllAvailable,
            int.MaxValue,
            today).OrderBy(r => r.Recipe.CookingMinutes).ThenByDescending(r => r.UrgentUsed).FirstOrDefault();

        var food = new StackPanel();

        food.Children.Add(
            SectionTitle("♨  Что приготовить?", "#54E8A3"));

        if (recommend == null)
        {
            food.Children.Add(
                Body("Пока нет подходящих рекомендаций. Добавьте продукты в раздел «Мои продукты»."));
        }
        else
        {
            food.Children.Add(new TextBlock
            {
                Text = recommend.Recipe.Name,
                FontSize = 21,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 8, 0, 5)
            });

            food.Children.Add(Body(
                $"{recommend.Recipe.CookingMinutes} мин. · Совпадение {recommend.Percent:0}%"));

            food.Children.Add(Body(
                string.Join("; ", recommend.Reasons)));

            var open = new Button
            {
                Content = "Подробнее о рецепте →",
                Style = (Style)FindResource("PrimaryButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 16, 0, 0)
            };

            open.Click += (_, _) =>
            {
                ShowPage("База рецептов");
                Dispatcher.BeginInvoke(new Action(() => ShowRecipeDetails(recommend.Recipe)), DispatcherPriority.Loaded);
            };

            food.Children.Add(open);
        }

        var foodVisual = new Grid();
        var foodImagePath = recommend?.Recipe?.ImagePath;
        var foodImage = new Image
        {
            Source = !string.IsNullOrWhiteSpace(foodImagePath) && File.Exists(foodImagePath)
                ? ImageLoader.TryLoad(foodImagePath) ?? new BitmapImage(new Uri("pack://application:,,,/Assets/kitchen-hero.png"))
                : new BitmapImage(new Uri("pack://application:,,,/Assets/kitchen-hero.png")),
            Stretch = System.Windows.Media.Stretch.UniformToFill,
            Opacity = 0.20,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Stretch,
            Width = 220
        };
        foodVisual.Children.Add(foodImage);
        foodVisual.Children.Add(food);
        var right = Card(
            foodVisual,
            18,
            new Thickness(18),
            new Thickness(8, 0, 0, 0));

        Grid.SetColumn(right, 1);
        columns.Children.Add(right);

        root.Children.Add(columns);

        root.Children.Add(new TextBlock
        {
            Text = "Ваш холодильник под контролем — данные обновляются автоматически из локального хранилища.",
            Foreground = Muted,
            FontSize = 12,
            Margin = new Thickness(4, 0, 0, 0)
        });

        return root;
    }

    private UIElement BuildKitchen()
    {
        var root = Stack(14);

        var top = new DockPanel();

        var add = new Button
        {
            Content = "+ Добавить продукт",
            Style = (Style)FindResource("PrimaryButton"),
            Background = Brush("#C7E8B4"),
            Foreground = Brush("#245B38")
        };
        add.MouseEnter += (_, _) => add.Background = Brush("#B7D99D");
        add.MouseLeave += (_, _) => add.Background = Brush("#C7E8B4");

        add.Click += (_, _) =>
        {
            var dialog = new ProductDialog { Owner = this };

            if (dialog.ShowDialog() == true)
            {
                _app.Inventory.Add(dialog.Result);

                _app.Log(
                    OperationType.Product,
                    "Добавлен продукт", dialog.Result);

                ShowPage("Мои продукты");
            }
        };

        DockPanel.SetDock(add, Dock.Right);

        top.Children.Add(add);
        top.Children.Add(SectionTitle("Мои продукты", "#45D6A0"));

        root.Children.Add(top);

        root.Children.Add(Body(
            $"Всего продуктов: {_app.Inventory.Items.Count}. Нажмите на карточку, чтобы посмотреть подробную информацию."));

        if (_app.Inventory.Items.Count == 0)
        {
            root.Children.Add(Body(
                "Список пока пуст. Нажмите «Добавить продукт», чтобы внести первую позицию."));
        }

        var cards = new UniformGrid { Columns = 2 };

        foreach (var product in _app.Inventory.Items.OrderBy(x => x.Name))
            cards.Children.Add(ProductCard(product, false));

        root.Children.Add(cards);

        return root;
    }

    private UIElement BuildExpiration()
    {
        var root = Stack(14);

        root.Children.Add(
            SectionTitle("Контроль сроков годности", "#F4C451"));

        root.Children.Add(Body(
            "Выберите продукт, чтобы открыть его подробную карточку. Удаление доступно из карточки продукта."));

        var today = DateOnly.FromDateTime(DateTime.Today);

        var groups = new[]
        {
            ("Просроченные", ExpirationStatus.Expired, "#F06A68"),
            ("Скоро испортятся", ExpirationStatus.Soon, "#F4C451"),
            ("Свежие продукты", ExpirationStatus.Fresh, "#45D6A0")
        };

        foreach (var group in groups)
        {
            var list = _app.Inventory.Items
                .Where(x => _app.Expiration.StatusOf(x, today) == group.Item2)
                .OrderBy(x => x.ExpirationDate)
                .ToList();

            if (list.Count == 0)
                continue;

            root.Children.Add(
                SectionTitle(group.Item1 + $" · {list.Count}", group.Item3));

            var cards = new UniformGrid { Columns = 2 };

            foreach (var product in list)
                cards.Children.Add(ProductCard(product, true));

            root.Children.Add(cards);
        }

        return root;
    }

    private Border ProductCard(Product product, bool showStatus)
    {
        int days = _app.Expiration.DaysLeft(
            product.ExpirationDate,
            DateOnly.FromDateTime(DateTime.Today));

        string status = days < 0
            ? $"Просрочен на {Math.Abs(days)} дн."
            : days == 0
                ? "Годен до сегодня"
                : $"Годен ещё {days} дн.";

        string color = days < 0
            ? "#F06A68"
            : days <= _app.Expiration.WarningDays
                ? "#F4C451"
                : "#45D6A0";

        var body = new StackPanel();
        var top = new DockPanel { LastChildFill = true };
        var visualFrame = new Border
        {
            Width = 56, Height = 56, CornerRadius = new CornerRadius(12),
            Background = Brush("#E7F0DE"), Margin = new Thickness(0, 0, 12, 8),
            ClipToBounds = true, VerticalAlignment = VerticalAlignment.Center
        };
        if (!string.IsNullOrWhiteSpace(product.ImagePath) && File.Exists(product.ImagePath))
        {
            try
            {
                visualFrame.Child = new Image
                {
                    Source = ImageLoader.TryLoad(product.ImagePath) ?? throw new IOException("Не удалось загрузить фото."),
                    Width = 56, Height = 56, Stretch = Stretch.UniformToFill
                };
            }
            catch
            {
                visualFrame.Child = new TextBlock { Text = CategoryIcon(product.Category), FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
        }
        else
        {
            visualFrame.Child = new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(product.Icon) ? CategoryIcon(product.Category) : product.Icon,
                FontSize = 27, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }
        DockPanel.SetDock(visualFrame, Dock.Left);
        top.Children.Add(visualFrame);

        var name = new TextBlock
        {
            Text = product.Name,
            FontSize = 17,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };

        top.Children.Add(name);
        body.Children.Add(top);

        body.Children.Add(Body(
            $"{product.Quantity:0.##} {product.Unit} · {Labels.Categories[(int)product.Category]}"));

        body.Children.Add(Body(
            $"{Labels.Storages[(int)product.Location]} · годен до {product.ExpirationDate:dd.MM.yyyy}"));

        if (showStatus)
        {
            body.Children.Add(new TextBlock
            {
                Text = status,
                Foreground = Brush(color),
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 6, 0, 0)
            });
        }

        var border = Card(
            body,
            13,
            new Thickness(15),
            new Thickness(5));

        border.Cursor = System.Windows.Input.Cursors.Hand;

        border.MouseLeftButtonUp += (_, _) => OpenProductInfo(product);
        border.MouseEnter += (_, _) => border.Background = _lightTheme ? Brush("#DDECCF") : Brush("#DDECCF");
        border.MouseLeave += (_, _) => border.Background = _lightTheme ? Brush("#FFFFFF") : Brush("#FFFFFF");

        return border;
    }

    private void OpenProductInfo(Product product)
    {
        var info = new ProductInfoWindow(product) { Owner = this };

        info.ShowDialog();

        if (info.ActionChosen == "edit")
        {
            var edit = new ProductDialog(product) { Owner = this };

            if (edit.ShowDialog() == true)
            {
                _app.Inventory.Save();

                _app.Log(
                    OperationType.Product,
                    "Изменён продукт", product);

                ShowPage(_currentPage);
            }
        }
        else if (info.ActionChosen == "delete"
            && Confirm(
                "Точно удалить продукт?",
                $"Вы действительно хотите удалить продукт «{product.Name}»?"))
        {
            _app.Inventory.Remove(product);

            _app.Log(
                OperationType.Product,
                "Удалён продукт", product);

            ShowPage(_currentPage);
        }
    }

    private UIElement BuildRecipes(bool baseRecipes)
    {
        var root = Stack(14);

        var title = baseRecipes ? "База рецептов" : "Мои рецепты";

        root.Children.Add(
            SectionTitle(title, baseRecipes ? "#72CDE8" : "#45D6A0"));

        var bar = new DockPanel();
        var container = new StackPanel();

        if (!baseRecipes)
        {
            var add = new Button
            {
                Content = "+ Добавить рецепт",
                Style = (Style)FindResource("PrimaryButton")
            };

            add.Click += (_, _) =>
            {
                var editor = new RecipeEditorWindow { Owner = this };

                if (editor.ShowDialog() == true)
                {
                    _app.RecipeRepo.Items.Add(editor.Result);
                    _app.RecipeRepo.Save();

                    _app.Log(
                        OperationType.Recipe,
                        "Добавлен рецепт", editor.Result);

                    ShowPage("Мои рецепты");
                }
            };

            DockPanel.SetDock(add, Dock.Right);
            bar.Children.Add(add);
        }

        var search = new TextBox
        {
            Width = 300,
            Height = 38,
            ToolTip = "Поиск по названию или ингредиентам",
            Text = ""
        };

        search.TextChanged += (_, _) =>
            RenderRecipeCards(container, baseRecipes, search.Text);

        bar.Children.Add(search);
        root.Children.Add(bar);

        root.Children.Add(Body(
            baseRecipes
                ? "Встроенные рецепты доступны для просмотра и приготовления. Их нельзя изменить или удалить."
                : "Здесь хранятся ваши рецепты. Их можно добавлять, редактировать и удалять."));

        root.Children.Add(container);

        RenderRecipeCards(container, baseRecipes, "");

        return root;
    }

    private void RenderRecipeCards(
        StackPanel container,
        bool baseRecipes,
        string query)
    {
        container.Children.Clear();

        var recipes = _app.RecipeRepo.Items
            .Where(r => r.IsDemo == baseRecipes)
            .Where(r =>
                string.IsNullOrWhiteSpace(query)
                || r.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                || r.Ingredients.Any(i =>
                    i.ProductName.Contains(query, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(r => r.Name)
            .ToList();

        if (recipes.Count == 0)
        {
            container.Children.Add(Body("Ничего не найдено."));
            return;
        }

        foreach (var recipe in recipes)
        {
            var panel = new StackPanel();

            panel.Children.Add(new TextBlock
            {
                Text = recipe.Name,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold
            });

            panel.Children.Add(Body(
                $"{Labels.RecipeCategories[(int)recipe.Category]} · {recipe.CookingMinutes} мин. · {recipe.Servings} порц."));

            var ingredients = recipe.Ingredients
                .Take(3)
                .Select(i => $"{i.ProductName} ({i.Quantity:0.##} {i.Unit})")
                .ToList();

            panel.Children.Add(Body(
                "Нужно: "
                + (ingredients.Count == 0
                    ? "ингредиенты не указаны"
                    : string.Join(", ", ingredients))
                + (recipe.Ingredients.Count > 3 ? " и другие" : "")));

            var actions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 8, 0, 0)
            };

            var detail = new Button
            {
                Content = "Подробнее →",
                Style = (Style)FindResource("PrimaryButton")
            };

            detail.Click += (_, _) => ShowRecipeDetails(recipe);
            actions.Children.Add(detail);

            if (baseRecipes)
            {
                var photo = new Button
                {
                    Content = string.IsNullOrWhiteSpace(recipe.ImagePath) ? "Добавить фото" : "Изменить фото",
                    Background = Brush("#E7F0DE"),
                    Foreground = Brush("#245B38"),
                    Margin = new Thickness(8, 0, 0, 0)
                };
                photo.Click += (_, _) =>
                {
                    var picker = new Microsoft.Win32.OpenFileDialog { Title = "Фото блюда", Filter = "Изображения|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
                    if (picker.ShowDialog(this) == true)
                    {
                        try
                        {
                            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FridgeFlow", "RecipeImages");
                            Directory.CreateDirectory(folder);
                            var target = Path.Combine(folder, Guid.NewGuid().ToString("N") + Path.GetExtension(picker.FileName));
                            File.Copy(picker.FileName, target, true);
                            recipe.ImagePath = target;
                            _app.RecipeRepo.Save();
                            RenderRecipeCards(container, baseRecipes, query);
                        }
                        catch (Exception ex) { new AppNoticeWindow("Не удалось добавить фото", ex.Message, "!") { Owner = this }.ShowDialog(); }
                    }
                };
                actions.Children.Add(photo);
            }

            if (!baseRecipes)
            {
                var edit = new Button
                {
                    Content = "Изменить",
                    Background = Panel2,
                    Foreground = Brush("#25352B"),
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(14, 9, 14, 9),
                    Margin = new Thickness(8, 0, 0, 0)
                };

                edit.Click += (_, _) =>
                {
                    var editor = new RecipeEditorWindow(recipe) { Owner = this };

                    if (editor.ShowDialog() == true)
                    {
                        _app.RecipeRepo.Save();

                        _app.Log(
                            OperationType.Recipe,
                            "Изменён рецепт", recipe);

                        ShowPage("Мои рецепты");
                    }
                };

                actions.Children.Add(edit);

                var del = new Button
                {
                    Content = "Удалить",
                    Background = Brush("#FCE9E7"),
                    Foreground = Brush("#A74445"),
                    BorderThickness = new Thickness(0),
                    Padding = new Thickness(14, 9, 14, 9),
                    Margin = new Thickness(8, 0, 0, 0)
                };

                
                {
                    if (Confirm(
                        "Удалить рецепт?",
                        $"Удалить ваш рецепт «{recipe.Name}»?"))
                    {
                        _app.RecipeRepo.Items.Remove(recipe);
                        _app.RecipeRepo.Save();

                        _app.Log(
                            OperationType.Recipe,
                            "Удалён рецепт", recipe);

                        ShowPage("Мои рецепты");
                    }
                };

                actions.Children.Add(del);
            }

            panel.Children.Add(actions);

            UIElement cardContent = panel;
            if (!string.IsNullOrWhiteSpace(recipe.ImagePath) && ImageLoader.TryLoad(recipe.ImagePath) is { } recipeBitmap)
            {
                var cardGrid = new Grid();
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition());
                cardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
                Grid.SetColumn(panel, 0);
                cardGrid.Children.Add(panel);
                var recipePhoto = new Image
                {
                    Source = recipeBitmap,
                    Width = 174,
                    Height = 156,
                    Stretch = System.Windows.Media.Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(12, 0, 0, 0)
                };
                Grid.SetColumn(recipePhoto, 1);
                cardGrid.Children.Add(recipePhoto);
                cardContent = cardGrid;
            }

            container.Children.Add(
                Card(cardContent, 14, new Thickness(16), new Thickness(0, 0, 0, 9)));
        }
    }

    private void ShowRecipeDetails(Recipe recipe)
    {
        var match = _app.Matcher.Match(
            new[] { recipe },
            MatchMode.Partial,
            180,
            DateOnly.FromDateTime(DateTime.Today)).FirstOrDefault();

        var dialog = new RecipeDialog(recipe, match) { Owner = this };

        var result = dialog.ShowDialog();

        if (result == true && dialog.ShouldCook)
        {
            try
            {
                _app.Cooking.Cook(recipe);

                _app.Log(
                    OperationType.Cooking,
                    "Приготовлено блюдо", recipe);

                new AppNoticeWindow(
                    "Готово!",
                    "Блюдо отмечено как приготовленное. Ингредиенты списаны.",
                    "✓")
                {
                    Owner = this
                }.ShowDialog();

                ShowPage(_currentPage);
            }
            catch (Exception ex)
            {
                new AppNoticeWindow(
                    "Не удалось приготовить",
                    ex.Message,
                    "!")
                {
                    Owner = this
                }.ShowDialog();
            }
        }
    }

    private UIElement BuildShoppingNotes()
    {
        var root = Stack(16);
        var lists = _app.ShoppingListsRepo.Items;
        var selected = _selectedShoppingListId.HasValue
            ? lists.FirstOrDefault(x => x.Id == _selectedShoppingListId.Value)
            : null;

        var heading = new DockPanel { LastChildFill = true };
        var create = new Button
        {
            Content = "+ Создать список",
            Style = (Style)FindResource("PrimaryButton"),
            VerticalAlignment = VerticalAlignment.Center
        };
        DockPanel.SetDock(create, Dock.Right);
        heading.Children.Add(create);
        heading.Children.Add(SectionTitle("Списки покупок", "#245B38"));
        root.Children.Add(heading);

        root.Children.Add(Body(selected == null
            ? "Ваши списки покупок. Создайте отдельный список для похода в магазин, а затем откройте его карточку."
            : "Редактируйте содержимое списка и сохраняйте изменения."));

        create.Click += (_, _) =>
        {
            var form = new Window
            {
                Title = "Создать список покупок", Width = 560, Height = 465, MinHeight = 465,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this, Background = Brush("#F8F8F0"), Foreground = Brush("#25352B"),
                ResizeMode = ResizeMode.NoResize
            };
            var panel = new StackPanel { Margin = new Thickness(24) };
            panel.Children.Add(new TextBlock { Text = "Название списка", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 7) });
            var nameBox = new TextBox { Text = "Покупки", Height = 40 };
            panel.Children.Add(nameBox);
            panel.Children.Add(new TextBlock { Text = "Содержание списка", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 18, 0, 7) });
            var contentBox = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Height = 170, VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(12) };
            panel.Children.Add(contentBox);
            var saveNew = new Button { Content = "Создать список", Style = (Style)FindResource("PrimaryButton"), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
            saveNew.Click += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(nameBox.Text))
                {
                    new AppNoticeWindow("Нужно название", "Введите название списка покупок.", "!") { Owner = form }.ShowDialog();
                    return;
                }
                form.DialogResult = true;
            };
            panel.Children.Add(saveNew);
            form.Content = panel;
            if (form.ShowDialog() == true)
            {
                var item = new ShoppingNoteList { Name = nameBox.Text.Trim(), Content = contentBox.Text.Trim(), UpdatedAt = DateTime.Now };
                _app.ShoppingListsRepo.Items.Add(item);
                _app.ShoppingListsRepo.Save();
                _app.Log(OperationType.Shopping, "Создан список", item);
                _selectedShoppingListId = null;
                ShowPage("Списки покупок");
            }
        };

        if (selected == null)
        {
            if (lists.Count == 0)
            {
                var empty = Card(new StackPanel
                {
                    Children = { new TextBlock { Text = "🛒", FontSize = 34, HorizontalAlignment = HorizontalAlignment.Center }, Body("Пока нет списков покупок. Нажмите «Создать список», чтобы добавить первый.") }
                }, 16, new Thickness(24), new Thickness(0, 8, 0, 0));
                root.Children.Add(empty);
                return root;
            }

            var cards = new UniformGrid { Columns = 3, Margin = new Thickness(0, 4, 0, 0) };
            foreach (var item in lists.OrderByDescending(x => x.UpdatedAt))
            {
                var lines = item.Content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                var preview = string.Join(" · ", lines.Take(2));
                if (string.IsNullOrWhiteSpace(preview)) preview = "Пока нет товаров";
                var content = new StackPanel();
                content.Children.Add(new TextBlock { Text = "🛒", FontSize = 27, Margin = new Thickness(0, 0, 0, 10) });
                content.Children.Add(new TextBlock { Text = item.Name, FontSize = 17, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
                content.Children.Add(new TextBlock { Text = $"{lines.Length} позиций", Foreground = Muted, FontSize = 12, Margin = new Thickness(0, 7, 0, 4) });
                content.Children.Add(new TextBlock { Text = preview, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxHeight = 38 });
                content.Children.Add(new TextBlock { Text = $"Изменён: {item.UpdatedAt:dd.MM.yyyy}", Foreground = Muted, FontSize = 11, Margin = new Thickness(0, 12, 0, 0) });
                var card = Card(content, 16, new Thickness(18), new Thickness(0, 0, 12, 12));
                card.Cursor = System.Windows.Input.Cursors.Hand;
                card.MouseLeftButtonUp += (_, _) => { _selectedShoppingListId = item.Id; ShowPage("Списки покупок"); };
                card.MouseEnter += (_, _) => card.Background = Brush("#E7F0DE");
                card.MouseLeave += (_, _) => card.Background = Brush("#FFFFFF");
                cards.Children.Add(card);
            }
            root.Children.Add(cards);
            return root;
        }

        var back = new Button { Content = "← Все списки", Background = Brush("#E7F0DE"), Foreground = Brush("#245B38"), BorderThickness = new Thickness(0), Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 0, 0, 4) };
        back.Click += (_, _) => { _selectedShoppingListId = null; ShowPage("Списки покупок"); };
        root.Children.Add(back);

        var editor = new TextBox
        {
            Text = selected.Content, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, MinHeight = 330,
            FontSize = 15, VerticalContentAlignment = VerticalAlignment.Top, Padding = new Thickness(16)
        };
        root.Children.Add(Card(editor, 14, new Thickness(10), new Thickness(0)));

        var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 0) };
        var save = new Button { Content = "Сохранить список", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 8, 0) };
        save.Click += (_, _) =>
        {
            selected.Content = editor.Text;
            selected.UpdatedAt = DateTime.Now;
            _app.ShoppingListsRepo.Save();
            _app.Log(OperationType.Shopping, "Обновлён список", selected);
            new AppNoticeWindow("Сохранено", "Изменения в списке сохранены.", "✓") { Owner = this }.ShowDialog();
            _selectedShoppingListId = null;
            ShowPage("Списки покупок");
        };
        var rename = new Button { Content = "Переименовать", Background = Brush("#E7F0DE"), Foreground = Brush("#245B38"), BorderThickness = new Thickness(0), Padding = new Thickness(14, 9, 14, 9), Margin = new Thickness(0, 0, 8, 0) };
        rename.Click += (_, _) =>
        {
            var name = Prompt("Переименовать список", "Новое название:", selected.Name);
            if (!string.IsNullOrWhiteSpace(name)) { selected.Name = name.Trim(); selected.UpdatedAt = DateTime.Now; _app.ShoppingListsRepo.Save(); ShowPage("Списки покупок"); }
        };
       var delete = new Button
        {
            Content = "Удалить список",
            Style = (Style)Application.Current.FindResource("DeleteButton")
        };

        delete.Click += (_, _) =>
        {
            if (Confirm("Удалить список?", $"Удалить список «{selected.Name}» вместе с его заметками?"))
            {
                _app.ShoppingListsRepo.Items.Remove(selected);
                _app.ShoppingListsRepo.Save();
                _selectedShoppingListId = null;
                ShowPage("Списки покупок");
            }
        };
        actions.Children.Add(save); actions.Children.Add(rename); actions.Children.Add(delete);
        root.Children.Add(actions);
        return root;
    }

    private UIElement BuildHistory()
    {
        var root = Stack(12);

        var top = new DockPanel();

        var clear = new Button
        {
            Content = "Очистить всю историю",
            Background = Brush("#713B3B"),
            Foreground = Brush("#25352B"),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(14, 9, 14, 9),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        clear.Template = RoundedButtonTemplate();
        clear.MouseEnter += (_, _) => clear.Background = Brush("#F4C7C3");
        clear.MouseLeave += (_, _) => clear.Background = Brush("#FCE9E7");

        clear.Click += (_, _) =>
        {
            if (Confirm(
                "Очистить историю?",
                "Все записи истории действий будут удалены без возможности восстановления."))
            {
                _app.OperationRepo.Items.Clear();
                _app.OperationRepo.Save();

                ShowPage("История действий");
            }
        };

        DockPanel.SetDock(clear, Dock.Right);

        top.Children.Add(clear);
        top.Children.Add(
            SectionTitle("История действий в приложении", "#72CDE8"));

        root.Children.Add(top);
        root.Children.Add(new Border { Height = 18, Background = Brushes.Transparent });

        var history = _app.OperationRepo.Items
            .OrderByDescending(x => x.At)
            .ToList();

        if (history.Count == 0)
            root.Children.Add(Body("История пока пуста."));

        foreach (var item in history)
        {
            var row = new Grid();

            row.ColumnDefinitions.Add(new ColumnDefinition());

            row.ColumnDefinitions.Add(
                new ColumnDefinition { Width = GridLength.Auto });

            var text = new StackPanel();

            text.Children.Add(new TextBlock
            {
                Text = $"{item.At:dd.MM.yyyy HH:mm} · {Labels.OperationTypes[(int)item.Type]}",
                Foreground = Brush("#9DB5A8"),
                FontSize = 11
            });

            text.Children.Add(new TextBlock
            {
                Text = item.Description,
                Foreground = Brush("#25352B"),
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            });

            row.Children.Add(text);

            var del = new Button
            {
                Content = "Удалить",
                Background = Brush("#713B3B"),
                Foreground = Brush("#25352B"),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(10, 6, 10, 6),
                Template = RoundedButtonTemplate(),
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };

            del.MouseEnter += (_, _) => del.Background = Brush("#F4C7C3");
            del.MouseLeave += (_, _) => del.Background = Brush("#FCE9E7");
            del.Click += (_, _) =>
            {
                _app.OperationRepo.Items.Remove(item);
                _app.OperationRepo.Save();

                ShowPage("История действий");
            };

            Grid.SetColumn(del, 1);
            row.Children.Add(del);

            root.Children.Add(
                Card(row, 11, new Thickness(13), new Thickness(0, 0, 0, 5)));
        }

        return root;
    }

    private UIElement BuildSettings()
    {
        var root = Stack(14);

        root.Children.Add(
            SectionTitle("Настройки приложения", "#A8F5D1"));

        root.Children.Add(Body(
            "За сколько дней до окончания срока продукт должен попадать в список предупреждений?"));

        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal
        };

        var days = new TextBox
        {
            Width = 90,
            Text = _app.Settings.ExpirationWarningDays.ToString(),
            Margin = new Thickness(0, 0, 12, 0)
        };

        var save = new Button
        {
            Content = "Сохранить настройки",
            Style = (Style)FindResource("PrimaryButton")
        };

        save.Click += (_, _) =>
        {
            if (int.TryParse(days.Text, out int value)
                && value >= 0
                && value <= 30)
            {
                _app.Settings.ExpirationWarningDays = value;
                _app.SaveSettings();

                _app.Log(
                    OperationType.Settings,
                    $"Изменён срок предупреждения: {value} дн.");

                new AppNoticeWindow(
                    "Сохранено",
                    "Настройки успешно сохранены.",
                    "✓")
                {
                    Owner = this
                }.ShowDialog();
            }
            else
            {
                new AppNoticeWindow(
                    "Проверьте значение",
                    "Введите число от 0 до 30.",
                    "!")
                {
                    Owner = this
                }.ShowDialog();
            }
        };

        row.Children.Add(days);
        row.Children.Add(save);

        root.Children.Add(row);

        root.Children.Add(Body(
            "Файлы данных находятся в папке: " + _app.DataDir));

        return root;
    }

    private bool Confirm(string title, string message)
    {
        var w = new Window
        {
            Title = title,
            Width = 440,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            ResizeMode = ResizeMode.NoResize,
            Background = Brush("#111916"),
            Foreground = Brush("#25352B")
        };

        var stack = new StackPanel
        {
            Margin = new Thickness(24)
        };

        stack.Children.Add(new TextBlock
        {
            Text = "ПОДТВЕРЖДЕНИЕ ДЕЙСТВИЯ",
            Foreground = Green,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold
        });

        stack.Children.Add(new TextBlock
        {
            Text = message,
            FontSize = 16,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 12, 0, 20)
        });

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        bool answer = false;

        var no = new Button
        {
            Content = "Нет",
            Padding = new Thickness(18, 9, 18, 9),
            Background = Panel2,
            Foreground = Brush("#25352B"),
            BorderThickness = new Thickness(0),
            Margin = new Thickness(0, 0, 8, 0)
        };

        no.Click += (_, _) => w.Close();

        var yes = new Button
        {
            Content = "Да, удалить",
            Tag = "Destructive",
            Style = (Style)Application.Current.FindResource("DeleteButton"),
            
            Padding = new Thickness(18, 9, 18, 9),
            Background = Brush("#FCE9E7"),
            Foreground = Brush("#A74445"),
            BorderThickness = new Thickness(0)
        };

        yes.Click += (_, _) =>
        {
            answer = true;
            w.Close();
        };

        buttons.Children.Add(no);
        buttons.Children.Add(yes);

        stack.Children.Add(buttons);

        w.Content = stack;
        w.ShowDialog();

        return answer;
    }

    private ControlTemplate RoundedButtonTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content); template.VisualTree = border; return template;
    }

    private string Prompt(string title, string label, string initial = "")
    {
        var w = new Window
        {
            Title = title,
            Width = 430,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = this,
            Background = Brush("#111916"),
            Foreground = Brush("#25352B")
        };

        var s = new StackPanel
        {
            Margin = new Thickness(22)
        };

        s.Children.Add(new TextBlock
        {
            Text = label,
            Margin = new Thickness(0, 0, 0, 8)
        });

        var input = new TextBox
        {
            Text = initial,
            MinWidth = 350
        };

        s.Children.Add(input);

        string result = null;

        var b = new Button
        {
            Content = "Сохранить",
            Style = (Style)FindResource("PrimaryButton"),
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 14, 0, 0)
        };

        b.Click += (_, _) =>
        {
            result = input.Text;
            w.DialogResult = true;
        };

        s.Children.Add(b);

        w.Content = s;

        w.Loaded += (_, _) => input.Focus();

        w.ShowDialog();

        return result;
    }

    private Border StatCard(
        string icon,
        string label,
        string value,
        string accent,
        Action onClick)
    {
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = icon + "   " + label,
            Foreground = Muted,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap
        });

        stack.Children.Add(new TextBlock
        {
            Text = value,
            Foreground = Brush(accent),
            FontSize = 30,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 8, 0, 0)
        });

        var card = Card(stack, 14, new Thickness(14), new Thickness(5, 0, 5, 0));
        card.Cursor = System.Windows.Input.Cursors.Hand;
        card.MouseLeftButtonUp += (_, _) => onClick();
        card.MouseEnter += (_, _) => card.Background = _lightTheme ? Brush("#DDECCF") : Brush("#DDECCF");
        card.MouseLeave += (_, _) => card.Background = _lightTheme ? Brush("#FFFFFF") : Brush("#FFFFFF");
        return card;
    }

    private static Border Card(
        UIElement content,
        double radius = 16,
        Thickness? padding = null,
        Thickness? margin = null)
    {
        return new Border
        {
            Background = Panel,
            BorderBrush = Brush("#E5EADF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(radius),
            Padding = padding ?? new Thickness(18),
            Margin = margin ?? new Thickness(0),
            Child = content
        };
    }

    private static StackPanel Stack(double gap)
    {
        return new StackPanel
        {
            Orientation = Orientation.Vertical
        };
    }

    private static TextBlock SectionTitle(string text, string color)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 19,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brush(color),
            Margin = new Thickness(0, 0, 0, 8)
        };
    }

    private static TextBlock Body(string text)
    {
        return new TextBlock
        {
            Text = text,
            FontSize = 13,
            Foreground = Muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 4)
        };
    }

    private static UIElement InlineRow(
        UIElement iconVisual,
        string name,
        string detail,
        string accent)
    {
        var grid = new Grid
        {
            Margin = new Thickness(0, 7, 0, 7)
        };

        grid.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(38) });

        grid.ColumnDefinitions.Add(new ColumnDefinition());

        grid.ColumnDefinitions.Add(
            new ColumnDefinition { Width = GridLength.Auto });

        if (iconVisual is FrameworkElement iconElement)
            iconElement.VerticalAlignment = VerticalAlignment.Center;

        Grid.SetColumn(iconVisual, 0);
        grid.Children.Add(iconVisual);

        var title = new TextBlock
        {
            Text = name,
            FontSize = 14,
            VerticalAlignment = VerticalAlignment.Center
        };

        Grid.SetColumn(title, 1);
        grid.Children.Add(title);

        var sub = new TextBlock
        {
            Text = detail,
            FontSize = 12,
            Foreground = Brush(accent),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0)
        };

        Grid.SetColumn(sub, 2);
        grid.Children.Add(sub);

        return new Border
        {
            BorderBrush = Brush("#30483D"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 5, 0, 5),
            Child = grid
        };
    }

    // Единый способ отображения значка продукта: фото -> выбранная иконка -> иконка категории.
    private static UIElement ProductIconVisual(Product product, double size)
    {
        if (!string.IsNullOrWhiteSpace(product.ImagePath) && File.Exists(product.ImagePath))
        {
            try
            {
                var image = new Image
                {
                    Source = ImageLoader.TryLoad(product.ImagePath) ?? throw new IOException("Не удалось загрузить фото."),
                    Width = size,
                    Height = size,
                    Stretch = Stretch.UniformToFill
                };

                return new Border
                {
                    Width = size,
                    Height = size,
                    CornerRadius = new CornerRadius(6),
                    ClipToBounds = true,
                    Child = image,
                    VerticalAlignment = VerticalAlignment.Center
                };
            }
            catch
            {
                // Если файл изображения повреждён или недоступен, ниже покажем иконку.
            }
        }

        return new TextBlock
        {
            Text = !string.IsNullOrWhiteSpace(product.Icon)
                ? product.Icon
                : CategoryIcon(product.Category),
            FontSize = size * 0.72,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
    }

    private static string CategoryIcon(ProductCategory c)
    {
        return c switch
        {
            ProductCategory.Dairy => "🥛",
            ProductCategory.Bakery => "🍞",
            ProductCategory.Fruits => "🍌",
            ProductCategory.Vegetables => "🍅",
            ProductCategory.Meat => "🍗",
            ProductCategory.Fish => "🐟",
            _ => "●"
        };
    }

    private static IEnumerable<T> FindVisualChildren<T>(
        DependencyObject dep) where T : DependencyObject
    {
        if (dep == null)
            yield break;

        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dep); i++)
        {
            var child = VisualTreeHelper.GetChild(dep, i);

            if (child is T t)
                yield return t;

            foreach (var nested in FindVisualChildren<T>(child))
                yield return nested;
        }
    }
}

public sealed class EnumLabelConverter : System.Windows.Data.IValueConverter
{
    private readonly string[] _labels;

    public EnumLabelConverter(string[] labels)
    {
        _labels = labels;
    }

    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value == null)
            return "";

        int index = value is Enum
            ? System.Convert.ToInt32(value)
            : int.TryParse(value.ToString(), out var parsed)
                ? parsed
                : -1;

        return index >= 0 && index < _labels.Length
            ? _labels[index]
            : value.ToString();
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        return System.Windows.Data.Binding.DoNothing;
    }
}

public sealed class ExpirationLabelConverter : System.Windows.Data.IValueConverter
{
    private readonly ExpirationService _service;

    public ExpirationLabelConverter(ExpirationService service)
    {
        _service = service;
    }

    public object Convert(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        if (value is DateOnly date)
        {
            int days = _service.DaysLeft(
                date,
                DateOnly.FromDateTime(DateTime.Today));

            return days < 0
                ? $"Просрочен ({Math.Abs(days)} дн.)"
                : days == 0
                    ? "Сегодня"
                    : days <= _service.WarningDays
                        ? $"Скоро ({days} дн.)"
                        : "Свежий";
        }

        return "";
    }

    public object ConvertBack(
        object value,
        Type targetType,
        object parameter,
        CultureInfo culture)
    {
        return System.Windows.Data.Binding.DoNothing;
    }
}