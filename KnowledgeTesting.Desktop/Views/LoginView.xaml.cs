using System.Windows;
using System.Windows.Controls;
using KnowledgeTesting.Desktop.Models;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class LoginView : UserControl
{
    private bool registerMode;

    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => LoginBox.Focus();
    }

    public event Action<AuthInfo>? LoggedIn;

    private void SwitchButton_Click(object sender, RoutedEventArgs e)
    {
        registerMode = !registerMode;
        TitleText.Text = registerMode ? "Регистрация" : "Вход";
        SubtitleText.Text = registerMode
            ? "Аккаунт студента нужен, чтобы сохранять результаты"
            : "Войдите, чтобы пройти тест или управлять тестами";
        SubmitButton.Content = registerMode ? "Создать аккаунт" : "Войти";
        SwitchButton.Content = registerMode ? "У меня уже есть аккаунт" : "Создать аккаунт студента";
        NamePanel.Visibility = registerMode ? Visibility.Visible : Visibility.Collapsed;
        ErrorText.Visibility = Visibility.Collapsed;
    }

    private async void SubmitButton_Click(object sender, RoutedEventArgs e)
    {
        var login = LoginBox.Text.Trim();
        var password = PasswordBox.Password;
        if (login.Length == 0 || password.Length == 0)
        {
            ShowError("Введите логин и пароль");
            return;
        }

        if (registerMode && NameBox.Text.Trim().Length < 3)
        {
            ShowError("Введите фамилию и имя");
            return;
        }

        SubmitButton.IsEnabled = false;
        ErrorText.Visibility = Visibility.Collapsed;
        try
        {
            var info = registerMode
                ? await App.Api.RegisterAsync(login, NameBox.Text.Trim(), password)
                : await App.Api.LoginAsync(login, password);
            LoggedIn?.Invoke(info);
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SubmitButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
