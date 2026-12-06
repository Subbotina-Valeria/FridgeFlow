using System.Windows;
namespace FridgeFlow;
public partial class AppNoticeWindow : Window
{
    public AppNoticeWindow(string title, string message, string icon)
    {
        InitializeComponent(); TitleText.Text = title; MessageText.Text = message; IconText.Text = icon;
    }
    private void Ok_Click(object sender, RoutedEventArgs e) => Close();
}
