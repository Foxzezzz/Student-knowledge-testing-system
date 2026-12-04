using System.Windows;
using System.Windows.Controls;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class AttemptsView : UserControl
{
    private readonly bool showAll;

    public AttemptsView(bool showAll)
    {
        InitializeComponent();
        this.showAll = showAll;
        TitleText.Text = showAll ? "Результаты" : "Мои результаты";
        SubtitleText.Text = showAll ? "Все попытки студентов, сначала новые" : "Ваши попытки, сначала новые";
        StudentColumn.Visibility = showAll ? Visibility.Visible : Visibility.Collapsed;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var rows = showAll ? await App.Api.GetAllAttemptsAsync() : await App.Api.GetMyAttemptsAsync();
            Grid.ItemsSource = rows;
            EmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
