using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using KnowledgeTesting.Desktop.Models;

namespace KnowledgeTesting.Desktop.Services;

public class ApiException : Exception
{
    public ApiException(string message) : base(message)
    {
    }
}

public class ApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient http;

    public ApiClient(string baseUrl)
    {
        http = new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = TimeSpan.FromSeconds(15) };
    }

    public AuthInfo? CurrentUser { get; private set; }

    public async Task<AuthInfo> LoginAsync(string login, string password)
    {
        var info = await SendAsync<AuthInfo>(HttpMethod.Post, "api/auth/login", new { login, password });
        SetUser(info);
        return info;
    }

    public async Task<AuthInfo> RegisterAsync(string login, string fullName, string password)
    {
        var info = await SendAsync<AuthInfo>(HttpMethod.Post, "api/auth/register", new { login, fullName, password });
        SetUser(info);
        return info;
    }

    public void Logout()
    {
        CurrentUser = null;
        http.DefaultRequestHeaders.Authorization = null;
    }

    public Task<List<TestSummary>> GetTestsAsync() =>
        SendAsync<List<TestSummary>>(HttpMethod.Get, "api/tests");

    public Task<TestDetails> GetTestAsync(int id) =>
        SendAsync<TestDetails>(HttpMethod.Get, $"api/tests/{id}");

    public Task<TestEdit> GetTestForEditAsync(int id) =>
        SendAsync<TestEdit>(HttpMethod.Get, $"api/tests/{id}/edit");

    public Task<TestSummary> CreateTestAsync(SaveTestRequest request) =>
        SendAsync<TestSummary>(HttpMethod.Post, "api/tests", request);

    public Task<TestSummary> UpdateTestAsync(int id, SaveTestRequest request) =>
        SendAsync<TestSummary>(HttpMethod.Put, $"api/tests/{id}", request);

    public Task DeleteTestAsync(int id) =>
        SendAsync<object>(HttpMethod.Delete, $"api/tests/{id}");

    public Task<AttemptResult> SubmitAttemptAsync(int testId, List<int> answers) =>
        SendAsync<AttemptResult>(HttpMethod.Post, $"api/tests/{testId}/attempts", new { answers });

    public Task<List<AttemptRow>> GetMyAttemptsAsync() =>
        SendAsync<List<AttemptRow>>(HttpMethod.Get, "api/attempts/my");

    public Task<List<AttemptRow>> GetAllAttemptsAsync() =>
        SendAsync<List<AttemptRow>>(HttpMethod.Get, "api/attempts");

    public Task<List<TestStats>> GetStatsAsync() =>
        SendAsync<List<TestStats>>(HttpMethod.Get, "api/stats");

    private void SetUser(AuthInfo info)
    {
        CurrentUser = info;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", info.Token);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException("Не удалось связаться с сервером. Проверьте, что API запущен.");
        }
        catch (TaskCanceledException)
        {
            throw new ApiException("Сервер не ответил вовремя.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new ApiException(await ReadErrorAsync(response));
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                return default!;
            return (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (document.RootElement.TryGetProperty("title", out var title) && title.GetString() is { Length: > 0 } text)
                return text;
        }
        catch (JsonException)
        {
        }

        return response.StatusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => "Нужно войти в систему заново.",
            System.Net.HttpStatusCode.Forbidden => "Недостаточно прав для этого действия.",
            System.Net.HttpStatusCode.NotFound => "Запрошенные данные не найдены.",
            _ => $"Сервер вернул ошибку {(int)response.StatusCode}."
        };
    }
}
