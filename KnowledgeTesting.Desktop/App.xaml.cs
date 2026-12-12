using System.Windows;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop;

public partial class App : Application
{
    public static ApiClient Api { get; } = new(ResolveBaseUrl());

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var uri = new Uri(ResolveBaseUrl());
        if (uri.Scheme == Uri.UriSchemeHttp && !uri.IsLoopback)
        {
            MessageBox.Show(
                "Адрес сервера использует незащищённое соединение HTTP. Пароли и токен будут передаваться открытым текстом. " +
                "Для работы по сети настройте HTTPS и укажите адрес вида https://... в переменной KT_API_URL.",
                "Небезопасное соединение", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string ResolveBaseUrl()
    {
        var url = Environment.GetEnvironmentVariable("KT_API_URL");
        if (string.IsNullOrWhiteSpace(url))
            url = "http://localhost:5080";
        return url.TrimEnd((char)47) + "/";
    }
}
