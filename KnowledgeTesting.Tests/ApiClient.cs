using System.Net.Http.Headers;
using System.Net.Http.Json;
using KnowledgeTesting.Api.Models;

namespace KnowledgeTesting.Tests;

public static class ApiClient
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
}
