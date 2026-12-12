using System.Windows;
using System.Windows.Controls;
using KnowledgeTesting.Desktop.Models;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class TestsView : UserControl
{
    public TestsView(bool isTeacher)
    {
        InitializeComponent();
        StudentVisibility = isTeacher ? Visibility.Collapsed : Visibility.Visible;
        TeacherVisibility = isTeacher ? Visibility.Visible : Visibility.Collapsed;
        NewButton.Visibility = TeacherVisibility;
        SubtitleText.Text = isTeacher ? "Создавайте и редактируйте тесты для студентов" : "Выберите тест и отвечайте по одному вопросу";
        DataContext = this;
        Loaded += async (_, _) => await LoadAsync();
    }

    public Visibility StudentVisibility { get; }
    public Visibility TeacherVisibility { get; }

    public event Action<TestSummary>? StartRequested;
    public event Action<TestSummary?>? EditRequested;

    private async Task LoadAsync()
    {
        try
        {
            TestsList.ItemsSource = await App.Api.GetTestsAsync();
            ErrorText.Visibility = Visibility.Collapsed;
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }

    private static TestSummary? SummaryOf(object sender) => (sender as FrameworkElement)?.DataContext as TestSummary;

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        if (SummaryOf(sender) is { } summary)
            StartRequested?.Invoke(summary);
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (SummaryOf(sender) is { } summary)
            EditRequested?.Invoke(summary);
    }

    private void NewButton_Click(object sender, RoutedEventArgs e) => EditRequested?.Invoke(null);

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (SummaryOf(sender) is not { } summary)
            return;

        var answer = MessageBox.Show(
            $"Удалить тест «{summary.Title}»? Он станет недоступен для прохождения, а результаты студентов сохранятся.",
            "Удаление теста",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        try
        {
            await App.Api.DeleteTestAsync(summary.Id);
            await LoadAsync();
        }
        catch (ApiException ex)
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
