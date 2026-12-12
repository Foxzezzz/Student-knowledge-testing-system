using System.Windows;
using System.Windows.Controls;
using KnowledgeTesting.Desktop.Models;

namespace KnowledgeTesting.Desktop.Views;

public partial class ShellView : UserControl
{
    private readonly AuthInfo user;

    public ShellView()
    {
        InitializeComponent();
        user = App.Api.CurrentUser!;
        UserNameText.Text = user.FullName;
        UserRoleText.Text = user.RoleText;
        BuildNavigation();
    }

    public event Action? LoggedOut;

    private void BuildNavigation()
    {
        AddNav("Тесты", ShowTests);
        if (user.IsTeacher)
        {
            AddNav("Результаты", () => PageHost.Content = new AttemptsView(true));
            AddNav("Статистика", () => PageHost.Content = new StatsView());
        }
        else
        {
            AddNav("Мои результаты", () => PageHost.Content = new AttemptsView(false));
        }

        ((RadioButton)NavPanel.Children[0]).IsChecked = true;
    }

    private void AddNav(string title, Action open)
    {
        var button = new RadioButton
        {
            Content = title,
            GroupName = "Navigation",
            Style = (Style)FindResource("NavButton")
        };
        button.Checked += (_, _) => open();
        NavPanel.Children.Add(button);
    }

    private void ShowTests()
    {
        var view = new TestsView(user.IsTeacher);
        view.StartRequested += StartTest;
        view.EditRequested += EditTest;
        PageHost.Content = view;
    }

    private async void StartTest(TestSummary summary)
    {
        try
        {
            var started = await App.Api.StartAttemptAsync(summary.Id);
            var details = started.Test;
            var run = new TestRunView(details, started.AttemptId);
            run.Cancelled += ShowTests;
            run.Finished += result =>
            {
                var resultView = new ResultView(details, result);
                resultView.Closed += ShowTests;
                PageHost.Content = resultView;
            };
            PageHost.Content = run;
        }
        catch (Services.ApiException ex)
        {
            MessageBox.Show(ex.Message, "Тестирование знаний", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void EditTest(TestSummary? summary)
    {
        try
        {
            TestEdit? edit = summary is null ? null : await App.Api.GetTestForEditAsync(summary.Id);
            var window = new TestEditorWindow(edit) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                ShowTests();
        }
        catch (Services.ApiException ex)
        {
            MessageBox.Show(ex.Message, "Тестирование знаний", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void LogoutButton_Click(object sender, RoutedEventArgs e)
    {
        App.Api.Logout();
        LoggedOut?.Invoke();
    }
}
