using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using KnowledgeTesting.Api.Models;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace KnowledgeTesting.Tests;

/// <summary>Разграничение прав доступа, срок действия токена и ограничение частоты запросов.</summary>
[Collection("Api")]
public class SecurityTests
{
    private readonly ApiFactory factory;

    public SecurityTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    private static readonly string[] ProtectedRoutes =
    {
        "GET /api/tests",
        "GET /api/tests/1",
        "GET /api/tests/1/edit",
        "POST /api/tests",
        "PUT /api/tests/1",
        "DELETE /api/tests/1",
        "POST /api/tests/1/attempts",
        "POST /api/attempts/1/finish",
        "GET /api/attempts/1",
        "GET /api/attempts/my",
        "GET /api/attempts",
        "GET /api/stats"
    };

    private static readonly string[] TeacherOnlyRoutes =
    {
        "GET /api/tests/1/edit",
        "POST /api/tests",
        "PUT /api/tests/1",
        "DELETE /api/tests/1",
        "GET /api/attempts",
        "GET /api/stats"
    };

    private static readonly string[] StudentOnlyRoutes =
    {
        "POST /api/tests/1/attempts",
        "POST /api/attempts/1/finish"
    };

    public static IEnumerable<object[]> Protected() => ProtectedRoutes.Select(route => new object[] { route });

    public static IEnumerable<object[]> TeacherOnly() => TeacherOnlyRoutes.Select(route => new object[] { route });

    public static IEnumerable<object[]> StudentOnly() => StudentOnlyRoutes.Select(route => new object[] { route });

    private static Task<HttpResponseMessage> CallAsync(HttpClient client, string route)
    {
        var parts = route.Split(' ');
        var request = new HttpRequestMessage(new HttpMethod(parts[0]), parts[1]);
        if (parts[0] is "POST" or "PUT")
            request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        return client.SendAsync(request);
    }

    [Theory]
    [MemberData(nameof(Protected))]
    public async Task ProtectedRoute_WithoutToken_Returns401(string route)
    {
        var response = await CallAsync(factory.CreateClient(), route);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(TeacherOnly))]
    public async Task TeacherRoute_AsStudent_Returns403(string route)
    {
        var student = await TestClients.StudentAsync(factory);
        var response = await CallAsync(student, route);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(StudentOnly))]
    public async Task StudentRoute_AsTeacher_Returns403(string route)
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var response = await CallAsync(teacher, route);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ExpiredToken_Returns401WithExpiredHint()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ApiFactory.JwtKey));
        var token = new JwtSecurityToken(
            "KnowledgeTesting",
            "KnowledgeTesting.Desktop",
            new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Student") },
            notBefore: DateTime.UtcNow.AddHours(-3),
            expires: DateTime.UtcNow.AddHours(-2),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        var response = await client.GetAsync("/api/tests");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains("expired", string.Join(" ", response.Headers.WwwAuthenticate.Select(item => item.ToString())), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TokenSignedWithOtherKey_Returns401()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("another-key-0123456789abcdefghijklmnop"));
        var token = new JwtSecurityToken(
            "KnowledgeTesting",
            "KnowledgeTesting.Desktop",
            new[] { new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Role, "Teacher") },
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(token));
        var response = await client.GetAsync("/api/attempts");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RepeatedLoginAttempts_AreRateLimited()
    {
        using var limited = ApiFactory.WithAuthLimit(3);
        var client = limited.CreateClient();
        var codes = new List<HttpStatusCode>();
        for (var i = 0; i < 6; i++)
        {
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("student", "wrong-password-" + i));
            codes.Add(response.StatusCode);
        }

        Assert.Equal(3, codes.Count(code => code == HttpStatusCode.Unauthorized));
        Assert.Equal(3, codes.Count(code => code == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task RateLimitedLogin_DoesNotBlockOtherRoutes()
    {
        using var limited = ApiFactory.WithAuthLimit(1);
        var client = limited.CreateClient();
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("student", "wrong-password"));
        var blocked = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("student", "wrong-password"));
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);

        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }
}
