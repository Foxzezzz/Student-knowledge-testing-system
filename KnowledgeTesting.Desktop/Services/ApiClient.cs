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

    public const string SessionExpiredMessage = "Срок действия сессии истёк. Войдите в систему заново.";

    public AuthInfo? CurrentUser { get; private set; }

    /// <summary>Возникает, когда токен истёк или сервер отклонил его.</summary>
    public event Action? SessionExpired;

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

    public Task<AttemptStart> StartAttemptAsync(int testId) =>
        SendAsync<AttemptStart>(HttpMethod.Post, $"api/tests/{testId}/attempts");

    public Task<AttemptResult> FinishAttemptAsync(int attemptId, List<int> answers) =>
        SendAsync<AttemptResult>(HttpMethod.Post, $"api/attempts/{attemptId}/finish", new { answers });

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

    private void ExpireSession()
    {
        CurrentUser = null;
        http.DefaultRequestHeaders.Authorization = null;
        SessionExpired?.Invoke();
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        var hadSession = CurrentUser is not null;
        if (CurrentUser is { } current && current.ExpiresAt.ToUniversalTime() <= DateTime.UtcNow)
        {
            ExpireSession();
            throw new ApiException(SessionExpiredMessage);
        }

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
        catch (InvalidOperationException)
        {
            throw new ApiException("Не удалось выполнить запрос. Проверьте адрес API (KT_API_URL).");
        }

        using (response)
        {
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized && hadSession)
            {
                ExpireSession();
                throw new ApiException(SessionExpiredMessage);
            }

            if (!response.IsSuccessStatusCode)
                throw new ApiException(await ReadErrorAsync(response));
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
                return default!;

            try
            {
                var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions);
                return result ?? throw new ApiException("Сервер вернул пустой ответ.");
            }
            catch (Exception ex) when (ex is JsonException or NotSupportedException or InvalidOperationException)
            {
                throw new ApiException("Сервер вернул некорректный ответ. Проверьте адрес API и версию сервера.");
            }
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
            System.Net.HttpStatusCode.TooManyRequests => "Слишком много запросов. Подождите минуту и повторите.",
            System.Net.HttpStatusCode.ServiceUnavailable => "Сервер временно недоступен. Повторите позже.",
            _ => $"Сервер вернул ошибку {(int)response.StatusCode}."
        };
    }
}
