using System.Windows;
using KnowledgeTesting.Desktop.Views;

namespace KnowledgeTesting.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        App.Api.SessionExpired += () => Dispatcher.Invoke(new Action(ShowLogin));
        ShowLogin();
    }

    private void ShowLogin()
    {
        var login = new LoginView();
        login.LoggedIn += _ => ShowShell();
        Host.Content = login;
    }

    private void ShowShell()
    {
        var shell = new ShellView();
        shell.LoggedOut += ShowLogin;
        Host.Content = shell;
    }
}
