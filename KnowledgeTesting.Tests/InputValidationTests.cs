using System.Net;
using System.Net.Http.Json;
using System.Text;
using KnowledgeTesting.Api.Models;
using Xunit;

namespace KnowledgeTesting.Tests;

/// <summary>Граничные случаи входных данных: ожидаемые ошибки пользователя не должны приводить к HTTP 500.</summary>
[Collection("Api")]
public class InputValidationTests
{
    private readonly ApiFactory factory;

    public InputValidationTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private static SaveTestRequest WithQuestion(QuestionEditDto question, string title = "Допустимое название") =>
        new(title, null, new List<QuestionEditDto> { question });

    public static IEnumerable<object[]> InvalidTests()
    {
        var valid = new List<string> { "Да", "Нет" };
        yield return new object[] { new SaveTestRequest("   ", null, new List<QuestionEditDto> { new(null, "Вопрос", valid, 0) }) };
        yield return new object[] { new SaveTestRequest("  ab  ", null, new List<QuestionEditDto> { new(null, "Вопрос", valid, 0) }) };
        yield return new object[] { new SaveTestRequest(new string('а', 151), null, new List<QuestionEditDto> { new(null, "Вопрос", valid, 0) }) };
        yield return new object[] { new SaveTestRequest("Название", new string('б', 501), new List<QuestionEditDto> { new(null, "Вопрос", valid, 0) }) };
        yield return new object[] { new SaveTestRequest("Название", null, new List<QuestionEditDto>()) };
        yield return new object[] { WithQuestion(new(null, "   ", valid, 0)) };
        yield return new object[] { WithQuestion(new(null, new string('в', 501), valid, 0)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", new List<string> { "Единственный" }, 0)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", new List<string> { "Да", "   " }, 0)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", Enumerable.Range(1, 11).Select(i => "Вариант " + i).ToList(), 0)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", new List<string> { "Да", new string('г', 301) }, 0)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", valid, -1)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", valid, 2)) };
        yield return new object[] { WithQuestion(new(null, "Вопрос", valid, null)) };
    }

    [Theory]
    [MemberData(nameof(InvalidTests))]
    public async Task CreateTest_WithInvalidData_Returns400AndSavesNothing(SaveTestRequest request)
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var before = await teacher.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");

        var response = await teacher.PostAsJsonAsync("/api/tests", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var after = await teacher.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");
        Assert.Equal(before!.Count, after!.Count);
    }

    [Theory]
    [MemberData(nameof(InvalidTests))]
    public async Task UpdateTest_WithInvalidData_Returns400AndKeepsOldVersion(SaveTestRequest request)
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест для проверки обновления");

        var response = await teacher.PutAsJsonAsync($"/api/tests/{test.Id}", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var current = await teacher.GetFromJsonAsync<TestEditDto>($"/api/tests/{test.Id}/edit");
        Assert.Equal("Тест для проверки обновления", current!.Title);
        Assert.Equal(2, current.Questions.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("не json")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("{\"title\":null,\"questions\":null}")]
    [InlineData("{\"title\":\"Название\",\"questions\":[null]}")]
    [InlineData("{\"title\":\"Название\",\"questions\":[{\"text\":\"Вопрос\",\"options\":null,\"correctOptionIndex\":0}]}")]
    [InlineData("{\"title\":\"Название\",\"questions\":[{\"text\":\"Вопрос\",\"options\":[\"а\",null],\"correctOptionIndex\":0}]}")]
    [InlineData("{\"title\":\"Название\",\"questions\":[{\"text\":\"Вопрос\",\"options\":[\"а\",\"б\"]}]}")]
    [InlineData("{\"title\":\"Название\",\"questions\":[{\"text\":\"Вопрос\",\"options\":[\"а\",\"б\"],\"correctOptionIndex\":\"x\"}]}")]
    public async Task CreateTest_WithBrokenJson_Returns400(string body)
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var response = await teacher.PostAsync("/api/tests", Json(body));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateTest_TrimsWhitespace()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var request = new SaveTestRequest("  Название с пробелами  ", "  описание  ", new List<QuestionEditDto>
        {
            new(null, "  Вопрос?  ", new List<string> { "  да  ", " нет " }, 1)
        });
        var response = await teacher.PostAsJsonAsync("/api/tests", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<TestSummaryDto>();
        Assert.Equal("Название с пробелами", summary!.Title);

        var edit = await teacher.GetFromJsonAsync<TestEditDto>($"/api/tests/{summary.Id}/edit");
        Assert.Equal("Вопрос?", edit!.Questions[0].Text);
        Assert.Equal(new[] { "да", "нет" }, edit.Questions[0].Options);
    }

    [Theory]
    [InlineData("ab", "Иван Иванов", "secret123")]
    [InlineData("  ab  ", "Иван Иванов", "secret123")]
    [InlineData("bad login", "Иван Иванов", "secret123")]
    [InlineData("логин", "Иван Иванов", "secret123")]
    [InlineData("valid.login", "  ab  ", "secret123")]
    [InlineData("valid.login", "   ", "secret123")]
    [InlineData("valid.login", "Иван Иванов", "short")]
    [InlineData("valid.login", "Иван Иванов", "        ")]
    public async Task Register_WithInvalidData_Returns400(string login, string fullName, string password)
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest(login, fullName, password));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_LoginDiffersOnlyByCaseAndSpaces_Returns409()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("  STUDENT  ", "Другой Студент", "secret123"));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_Concurrently_WithSameLogin_CreatesSingleUser()
    {
        var login = "race" + Guid.NewGuid().ToString("N")[..8];
        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            factory.CreateClient().PostAsJsonAsync("/api/auth/register", new RegisterRequest(login, "Гоночный Студент", "secret123"))));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        Assert.All(responses, response => Assert.True(
            response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict,
            $"Неожиданный код ответа: {(int)response.StatusCode}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"login\":null,\"password\":null}")]
    [InlineData("{\"login\":\"   \",\"password\":\"x\"}")]
    public async Task Login_WithMissingFields_Returns400(string body)
    {
        var response = await factory.CreateClient().PostAsync("/api/auth/login", Json(body));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithVeryLongPassword_Returns400()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginRequest("student", new string('x', 5000)));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"answers\":null}")]
    [InlineData("{\"answers\":[\"a\"]}")]
    public async Task FinishAttempt_WithBrokenJson_Returns400(string body)
    {
        var student = await TestClients.NewStudentAsync(factory);
        var started = await TestClients.StartAsync(student, 1);
        var response = await student.PostAsync($"/api/attempts/{started.AttemptId}/finish", Json(body));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FinishAttempt_WithNegativeOption_Returns400()
    {
        var student = await TestClients.NewStudentAsync(factory);
        var started = await TestClients.StartAsync(student, 1);
        var response = await TestClients.FinishAsync(student, started.AttemptId, -1, 0, 0, 0, 0, 0);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task FinishAttempt_FailedValidation_AllowsCorrectRetry()
    {
        var student = await TestClients.NewStudentAsync(factory);
        var started = await TestClients.StartAsync(student, 1);
        var wrong = await TestClients.FinishAsync(student, started.AttemptId, 0, 0, 0, 0, 0, 99);
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        var retry = await TestClients.FinishAsync(student, started.AttemptId, 0, 1, 0, 1, 1, 2);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
    }
}
