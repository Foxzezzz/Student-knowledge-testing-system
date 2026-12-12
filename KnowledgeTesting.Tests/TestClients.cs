using System.Net.Http.Headers;
using System.Net.Http.Json;
using KnowledgeTesting.Api.Models;

namespace KnowledgeTesting.Tests;

public static class TestClients
{
    public static async Task<HttpClient> LoginAsync(ApiFactory factory, string login, string password)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(login, password));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    public static Task<HttpClient> StudentAsync(ApiFactory factory) =>
        LoginAsync(factory, ApiFactory.StudentLogin, ApiFactory.StudentPassword);

    public static Task<HttpClient> TeacherAsync(ApiFactory factory) =>
        LoginAsync(factory, ApiFactory.TeacherLogin, ApiFactory.TeacherPassword);

    /// <summary>Регистрирует нового студента с уникальным логином и возвращает авторизованного клиента.</summary>
    public static async Task<HttpClient> NewStudentAsync(ApiFactory factory)
    {
        var client = factory.CreateClient();
        var login = "student" + Guid.NewGuid().ToString("N")[..8];
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(login, "Тестовый Студент", "secret123"));
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    /// <summary>Тест из двух вопросов: правильные ответы 1 и 0.</summary>
    public static SaveTestRequest SampleTest(string title) => new(
        title,
        "Короткий тест для проверки",
        new List<QuestionEditDto>
        {
            new(null, "Сколько будет два плюс два?", new List<string> { "3", "4", "5" }, 1),
            new(null, "Столица России?", new List<string> { "Москва", "Казань" }, 0)
        });

    public static async Task<TestSummaryDto> CreateTestAsync(HttpClient teacher, string title)
    {
        var response = await teacher.PostAsJsonAsync("/api/tests", SampleTest(title));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TestSummaryDto>())!;
    }

    public static async Task<AttemptStartDto> StartAsync(HttpClient student, int testId)
    {
        var response = await student.PostAsync($"/api/tests/{testId}/attempts", null);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AttemptStartDto>())!;
    }

    public static Task<HttpResponseMessage> FinishAsync(HttpClient student, int attemptId, params int[] answers) =>
        student.PostAsJsonAsync($"/api/attempts/{attemptId}/finish", new SubmitAttemptRequest(answers.ToList()));

    /// <summary>Проходит тест целиком: начало и завершение попытки.</summary>
    public static async Task<AttemptResultDto> TakeAsync(HttpClient student, int testId, params int[] answers)
    {
        var started = await StartAsync(student, testId);
        var response = await FinishAsync(student, started.AttemptId, answers);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AttemptResultDto>())!;
    }
}
