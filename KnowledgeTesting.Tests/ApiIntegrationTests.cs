using System.Net;
using System.Net.Http.Json;
using KnowledgeTesting.Api.Models;
using Xunit;

namespace KnowledgeTesting.Tests;

public class ApiIntegrationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory factory;

    public ApiIntegrationTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    private static SaveTestRequest SampleTest(string title) => new(
        title,
        "Короткий тест для проверки",
        new List<QuestionEditDto>
        {
            new(null, "Сколько будет два плюс два?", new List<string> { "3", "4", "5" }, 1),
            new(null, "Столица России?", new List<string> { "Москва", "Казань" }, 0)
        });

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenAndRole()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(ApiFactory.TeacherLogin, ApiFactory.TeacherPassword));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("Teacher", auth!.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(ApiFactory.StudentLogin, "wrong-password"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithTakenLogin_Returns409()
    {
        var client = factory.CreateClient();
        var request = new RegisterRequest(ApiFactory.StudentLogin, "Другой Студент", "secret123");
        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_NewStudent_CanLoginImmediately()
    {
        var client = factory.CreateClient();
        var login = "newbie" + Guid.NewGuid().ToString("N")[..6];
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(login, "Новый Студент", "secret123"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal("Student", auth!.Role);
    }

    [Fact]
    public async Task Tests_WithoutToken_Returns401()
    {
        var response = await factory.CreateClient().GetAsync("/api/tests");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotCreateTest_Returns403()
    {
        var client = await ApiClient.StudentAsync(factory);
        var response = await client.PostAsJsonAsync("/api/tests", SampleTest("Чужой тест"));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task StudentQuestions_DoNotContainCorrectAnswers()
    {
        var client = await ApiClient.StudentAsync(factory);
        var json = await client.GetStringAsync("/api/tests/1");
        Assert.DoesNotContain("correctOptionIndex", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Teacher_CreatesTest_StudentSeesItInList()
    {
        var teacher = await ApiClient.TeacherAsync(factory);
        var created = await teacher.PostAsJsonAsync("/api/tests", SampleTest("Тест преподавателя"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var student = await ApiClient.StudentAsync(factory);
        var list = await student.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");
        Assert.Contains(list!, item => item.Title == "Тест преподавателя" && item.QuestionCount == 2);
    }

    [Fact]
    public async Task Teacher_CreateTestWithWrongCorrectIndex_Returns400()
    {
        var teacher = await ApiClient.TeacherAsync(factory);
        var request = new SaveTestRequest("Сломанный тест", null, new List<QuestionEditDto>
        {
            new(null, "Вопрос", new List<string> { "Да", "Нет" }, 5)
        });
        var response = await teacher.PostAsJsonAsync("/api/tests", request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Submit_AllCorrectAnswers_Returns100AndSavesAttempt()
    {
        var teacher = await ApiClient.TeacherAsync(factory);
        var created = await teacher.PostAsJsonAsync("/api/tests", SampleTest("Тест на сто процентов"));
        var summary = await created.Content.ReadFromJsonAsync<TestSummaryDto>();

        var student = await ApiClient.StudentAsync(factory);
        var response = await student.PostAsJsonAsync($"/api/tests/{summary!.Id}/attempts", new SubmitAttemptRequest(new List<int> { 1, 0 }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AttemptResultDto>();
        Assert.Equal(2, result!.Correct);
        Assert.Equal(100, result.Percentage);

        var mine = await student.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts/my");
        Assert.Contains(mine!, row => row.Id == result.AttemptId);
    }

    [Fact]
    public async Task Submit_PartiallyCorrect_CalculatesPercentage()
    {
        var teacher = await ApiClient.TeacherAsync(factory);
        var created = await teacher.PostAsJsonAsync("/api/tests", SampleTest("Тест на половину"));
        var summary = await created.Content.ReadFromJsonAsync<TestSummaryDto>();

        var student = await ApiClient.StudentAsync(factory);
        var response = await student.PostAsJsonAsync($"/api/tests/{summary!.Id}/attempts", new SubmitAttemptRequest(new List<int> { 1, 1 }));
        var result = await response.Content.ReadFromJsonAsync<AttemptResultDto>();
        Assert.Equal(1, result!.Correct);
        Assert.Equal(50, result.Percentage);
        Assert.False(result.Review[1].IsCorrect);
    }

    [Fact]
    public async Task Submit_WrongNumberOfAnswers_Returns400()
    {
        var student = await ApiClient.StudentAsync(factory);
        var response = await student.PostAsJsonAsync("/api/tests/1/attempts", new SubmitAttemptRequest(new List<int> { 0 }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Submit_OptionOutOfRange_Returns400()
    {
        var student = await ApiClient.StudentAsync(factory);
        var response = await student.PostAsJsonAsync("/api/tests/1/attempts", new SubmitAttemptRequest(new List<int> { 0, 1, 0, 1, 1, 99 }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Submit_ToMissingTest_Returns404()
    {
        var student = await ApiClient.StudentAsync(factory);
        var response = await student.PostAsJsonAsync("/api/tests/9999/attempts", new SubmitAttemptRequest(new List<int> { 0 }));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Student_CannotReadAllAttempts_Returns403()
    {
        var student = await ApiClient.StudentAsync(factory);
        var response = await student.GetAsync("/api/attempts");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_SeesStatsForSubmittedAttempts()
    {
        var student = await ApiClient.StudentAsync(factory);
        await student.PostAsJsonAsync("/api/tests/2/attempts", new SubmitAttemptRequest(new List<int> { 0, 0, 1, 1, 2, 0 }));

        var teacher = await ApiClient.TeacherAsync(factory);
        var stats = await teacher.GetFromJsonAsync<List<TestStatsDto>>("/api/stats");
        Assert.Contains(stats!, item => item.TestId == 2 && item.Attempts >= 1);
    }

    [Fact]
    public async Task Teacher_DeletesTest_ItDisappearsFromList()
    {
        var teacher = await ApiClient.TeacherAsync(factory);
        var created = await teacher.PostAsJsonAsync("/api/tests", SampleTest("Временный тест"));
        var summary = await created.Content.ReadFromJsonAsync<TestSummaryDto>();

        var deleted = await teacher.DeleteAsync($"/api/tests/{summary!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var list = await teacher.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");
        Assert.DoesNotContain(list!, item => item.Id == summary.Id);
    }
}
