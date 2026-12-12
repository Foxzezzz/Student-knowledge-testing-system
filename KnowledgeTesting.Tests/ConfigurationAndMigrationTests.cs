using System.Net.Http.Json;
using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Models;
using KnowledgeTesting.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace KnowledgeTesting.Tests;

public class ConfigurationChecksTests
{
    private const string GoodKey = "q7Zr3mP9xLk2VbN8cTd5HfJw1YsA6gUe";

    private static IConfiguration Build(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static Dictionary<string, string?> Valid() => new()
    {
        ["ConnectionStrings:Default"] = "Host=db;Database=kt;Username=postgres;Password=s3cretPass",
        ["Jwt:Key"] = GoodKey
    };

    [Fact]
    public void ValidConfiguration_HasNoErrors()
    {
        Assert.Empty(ConfigurationChecks.Validate(Build(Valid()), isDevelopment: false));
    }

    [Fact]
    public void MissingConnectionString_IsReported()
    {
        var values = Valid();
        values.Remove("ConnectionStrings:Default");
        Assert.NotEmpty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }

    [Theory]
    [InlineData("short")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("замените_на_случайную_строку_не_короче_32_символов")]
    public void WeakJwtKey_IsReported(string key)
    {
        var values = Valid();
        values["Jwt:Key"] = key;
        Assert.NotEmpty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }

    [Fact]
    public void PlaceholderDatabasePassword_IsReported()
    {
        var values = Valid();
        values["ConnectionStrings:Default"] = "Host=db;Database=kt;Username=postgres;Password=замените_на_свой_пароль";
        Assert.NotEmpty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }

    [Theory]
    [InlineData("Seed:Teacher:Password", "Teacher#2026")]
    [InlineData("Seed:Student:Password", "Student#2026")]
    public void DemoPasswordInProduction_IsRejected(string key, string password)
    {
        var values = Valid();
        values[key] = password;
        Assert.NotEmpty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }

    [Fact]
    public void DemoPassword_IsAllowedInDevelopmentAndWithExplicitDemoFlag()
    {
        var values = Valid();
        values["Seed:Teacher:Password"] = "Teacher#2026";
        Assert.Empty(ConfigurationChecks.Validate(Build(values), isDevelopment: true));

        values["Seed:AllowDemoCredentials"] = "true";
        Assert.Empty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }

    [Fact]
    public void ShortSeedPassword_IsRejectedEvenInDemoMode()
    {
        var values = Valid();
        values["Seed:AllowDemoCredentials"] = "true";
        values["Seed:Student:Password"] = "1234";
        Assert.NotEmpty(ConfigurationChecks.Validate(Build(values), isDevelopment: true));
    }

    [Fact]
    public void EmptySeedPassword_IsAllowed()
    {
        var values = Valid();
        values["Seed:Teacher:Login"] = "teacher";
        values["Seed:Teacher:Password"] = "";
        Assert.Empty(ConfigurationChecks.Validate(Build(values), isDevelopment: false));
    }
}

public class DatabaseExceptionHandlerTests
{
    private static DefaultHttpContext CreateContext() => new() { Response = { Body = new MemoryStream() } };

    [Fact]
    public async Task DatabaseError_IsConvertedTo503()
    {
        var handler = new DatabaseExceptionHandler(Microsoft.Extensions.Logging.Abstractions.NullLogger<DatabaseExceptionHandler>.Instance);
        var context = CreateContext();
        var handled = await handler.TryHandleAsync(context, new DbUpdateException("сбой"), CancellationToken.None);
        Assert.True(handled);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable, context.Response.StatusCode);
    }

    [Fact]
    public async Task OtherErrors_AreNotHandled()
    {
        var handler = new DatabaseExceptionHandler(Microsoft.Extensions.Logging.Abstractions.NullLogger<DatabaseExceptionHandler>.Instance);
        var handled = await handler.TryHandleAsync(CreateContext(), new ArgumentException("другая ошибка"), CancellationToken.None);
        Assert.False(handled);
    }
}

[Collection("Api")]
public class DatabaseLifecycleTests
{
    private readonly ApiFactory factory;

    public DatabaseLifecycleTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public void Migrations_MatchCurrentModel()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(db.Database.GetPendingMigrations());
    }

    [Fact]
    public async Task RestartWithExistingDatabase_KeepsDataAndDoesNotDuplicateSeed()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест до перезапуска");
        var result = await TestClients.TakeAsync(student, test.Id, 1, 0);

        using var restarted = ApiFactory.AttachTo(factory);
        var teacherAfter = await TestClients.TeacherAsync(restarted);
        var list = await teacherAfter.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");

        Assert.Contains(list!, item => item.Id == test.Id);
        Assert.Single(list!, item => item.Title == "Основы C#");
        var attempts = await teacherAfter.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts");
        Assert.Contains(attempts!, item => item.Id == result.AttemptId);
    }

    [Fact]
    public async Task SeedUsers_AreNotDuplicatedOnRestart()
    {
        using var restarted = ApiFactory.AttachTo(factory);
        using var scope = restarted.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Users.CountAsync(user => user.Login == ApiFactory.TeacherLogin));
        Assert.Equal(1, await db.Users.CountAsync(user => user.Login == ApiFactory.StudentLogin));
    }
}
