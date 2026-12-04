using System.Windows;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop;

public partial class App : Application
{
    public static ApiClient Api { get; } = new(ResolveBaseUrl());

    private static string ResolveBaseUrl()
    {
        var url = Environment.GetEnvironmentVariable("KT_API_URL");
        if (string.IsNullOrWhiteSpace(url))
            url = "http://localhost:5080";
        return url.TrimEnd('/') + "/";
    }
}
