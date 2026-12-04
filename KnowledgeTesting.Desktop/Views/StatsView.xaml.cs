using System.Windows;
using System.Windows.Controls;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class StatsView : UserControl
{
    public StatsView()
    {
        InitializeComponent();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var stats = (await App.Api.GetStatsAsync()).OrderByDescending(item => item.AveragePercentage).ToList();
            StatsList.ItemsSource = stats;
            var total = stats.Sum(item => item.Attempts);
            TotalText.Text = total.ToString();
            TestsText.Text = stats.Count.ToString();
            AverageText.Text = total == 0
                ? "0%"
                : $"{stats.Sum(item => item.AveragePercentage * item.Attempts) / total:0}%";
            EmptyText.Visibility = stats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
