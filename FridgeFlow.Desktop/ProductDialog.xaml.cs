using System.Windows;
using FridgeFlow.Models;

namespace FridgeFlow;

public partial class ProductDialog : Window
{
    public Product Result { get; private set; }
    private readonly Product _editing;
    private string _imagePath = "";
    private static readonly string[] ProductIcons = { "🥑", "🍎", "🍌", "🍅", "🥕", "🥦", "🥛", "🧀", "🍞", "🥚", "🍗", "🐟", "🍚", "🥫", "🧃", "🍓", "🍇", "🥔", "🧅", "🧄" };
    public ProductDialog(Product editing = null)
    {
        InitializeComponent();
        _editing = editing;
        IconBox.ItemsSource = ProductIcons; IconBox.SelectedItem = "🥑";
        CategoryBox.ItemsSource = Labels.Categories; CategoryBox.SelectedIndex = 0;
        UnitBox.ItemsSource = Labels.Units; UnitBox.SelectedIndex = 0;
        LocationBox.ItemsSource = Labels.Storages; LocationBox.SelectedIndex = 0;
        PurchaseDateBox.SelectedDate = DateTime.Today;
        ExpiryDateBox.SelectedDate = DateTime.Today.AddDays(7);
        if (_editing != null)
        {
            Title = "Редактировать продукт";
            ModeLabel.Text = "РЕДАКТИРОВАНИЕ ПРОДУКТА";
            HeaderTitle.Text = "Редактировать продукт"; SaveButton.Content = "Сохранить изменения";
            NameBox.Text = _editing.Name; CategoryBox.SelectedIndex = (int)_editing.Category;
            QuantityBox.Text = _editing.Quantity.ToString();
            var units = Labels.Units.Concat(new[] { _editing.Unit }).Distinct().ToArray();
            UnitBox.ItemsSource = units; UnitBox.SelectedItem = _editing.Unit;
            PriceBox.Text = _editing.PricePerUnit.ToString(); PurchaseDateBox.SelectedDate = _editing.PurchaseDate.ToDateTime(TimeOnly.MinValue);
            ExpiryDateBox.SelectedDate = _editing.ExpirationDate.ToDateTime(TimeOnly.MinValue); LocationBox.SelectedIndex = (int)_editing.Location;
            DescriptionBox.Text = _editing.Description;
            IconBox.SelectedItem = ProductIcons.Contains(_editing.Icon) ? _editing.Icon : "🥑";
            _imagePath = _editing.ImagePath ?? "";
            ImageStatus.Text = string.IsNullOrWhiteSpace(_imagePath) ? "Фото не выбрано" : "Фото продукта выбрано";
            LoadImagePreview();
        }
    }
    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) || !decimal.TryParse(QuantityBox.Text, out var quantity) || !decimal.TryParse(PriceBox.Text, out var price) || PurchaseDateBox.SelectedDate == null || ExpiryDateBox.SelectedDate == null)
        {
            new AppNoticeWindow("Проверьте данные", "Укажите название, корректное количество, цену и обе даты.", "!") { Owner = this }.ShowDialog(); return;
        }
        try
        {
            if (_editing != null)
            {
                _editing.Update(NameBox.Text, (ProductCategory)CategoryBox.SelectedIndex, quantity, UnitBox.SelectedItem?.ToString() ?? "шт",
                    DateOnly.FromDateTime(PurchaseDateBox.SelectedDate.Value), DateOnly.FromDateTime(ExpiryDateBox.SelectedDate.Value),
                    (StorageLocation)LocationBox.SelectedIndex, price, DescriptionBox.Text, IconBox.SelectedItem?.ToString() ?? "🥑", _imagePath);
                Result = _editing;
            }
            else Result = new Product(NameBox.Text, (ProductCategory)CategoryBox.SelectedIndex, quantity, UnitBox.SelectedItem?.ToString() ?? "шт",
                DateOnly.FromDateTime(PurchaseDateBox.SelectedDate.Value), DateOnly.FromDateTime(ExpiryDateBox.SelectedDate.Value),
                (StorageLocation)LocationBox.SelectedIndex, price, DescriptionBox.Text, IconBox.SelectedItem?.ToString() ?? "🥑", _imagePath);
            DialogResult = true;
        }
        catch (Exception ex) { new AppNoticeWindow("Не удалось добавить продукт", ex.Message, "!") { Owner = this }.ShowDialog(); }
    }
    private void ChooseImage_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Выберите изображение продукта",
            Filter = "Изображения|*.png;*.jpg;*.jpeg;*.webp;*.bmp"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FridgeFlow", "ProductImages");
            Directory.CreateDirectory(folder);
            var extension = Path.GetExtension(dialog.FileName);
            var target = Path.Combine(folder, Guid.NewGuid().ToString("N") + extension);
            File.Copy(dialog.FileName, target, true);
            _imagePath = target;
            LoadImagePreview();
            ImageStatus.Text = "Фото выбрано: " + Path.GetFileName(target);
        }
        catch (Exception ex) { new AppNoticeWindow("Не удалось добавить фото", ex.Message, "!") { Owner = this }.ShowDialog(); }
    }

    private void LoadImagePreview()
    {
        try
        {
            bool hasPhoto = !string.IsNullOrWhiteSpace(_imagePath) && File.Exists(_imagePath);
            ImagePreview.Source = hasPhoto
                ? new System.Windows.Media.Imaging.BitmapImage(new Uri(_imagePath))
                : null;
            ImagePreview.Visibility = hasPhoto ? Visibility.Visible : Visibility.Collapsed;
            IconPreview.Visibility = hasPhoto ? Visibility.Collapsed : Visibility.Visible;
            IconPreview.Text = IconBox.SelectedItem?.ToString() ?? "🥑";
        }
        catch
        {
            ImagePreview.Source = null;
            ImagePreview.Visibility = Visibility.Collapsed;
            IconPreview.Visibility = Visibility.Visible;
        }
    }

    private void IconBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (IconPreview != null && string.IsNullOrWhiteSpace(_imagePath))
            IconPreview.Text = IconBox.SelectedItem?.ToString() ?? "🥑";
    }

    private void RemoveImage_Click(object sender, RoutedEventArgs e)
    {
        _imagePath = "";
        LoadImagePreview();
        ImageStatus.Text = "Фото удалено — будет использоваться выбранная иконка";
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
