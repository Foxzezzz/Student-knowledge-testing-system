using System.Net;
using System.Net.Http.Json;
using KnowledgeTesting.Api.Models;
using Xunit;

namespace KnowledgeTesting.Tests;

/// <summary>Сохранность истории попыток при архивировании и редактировании тестов.</summary>
[Collection("Api")]
public class AttemptHistoryTests
{
    private readonly ApiFactory factory;

    public AttemptHistoryTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task DeletingTest_KeepsAttemptsAndReview()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест для удаления");
        var result = await TestClients.TakeAsync(student, test.Id, 1, 1);

        var deleted = await teacher.DeleteAsync($"/api/tests/{test.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var mine = await student.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts/my");
        var row = Assert.Single(mine!, item => item.Id == result.AttemptId);
        Assert.Equal("Тест для удаления", row.TestTitle);

        var all = await teacher.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts");
        Assert.Contains(all!, item => item.Id == result.AttemptId);

        var details = await student.GetFromJsonAsync<AttemptResultDto>($"/api/attempts/{result.AttemptId}");
        Assert.Equal(2, details!.Review.Count);
        Assert.Equal("Сколько будет два плюс два?", details.Review[0].QuestionText);
        Assert.Equal(new[] { "3", "4", "5" }, details.Review[0].Options);
    }

    [Fact]
    public async Task ArchivedTest_CannotBeStartedByStudents()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Архивный тест");
        await teacher.DeleteAsync($"/api/tests/{test.Id}");

        var list = await student.GetFromJsonAsync<List<TestSummaryDto>>("/api/tests");
        Assert.DoesNotContain(list!, item => item.Id == test.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync($"/api/tests/{test.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await student.PostAsync($"/api/tests/{test.Id}/attempts", null)).StatusCode);
    }

    [Fact]
    public async Task EditingTest_DoesNotChangeEarlierResults()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест для редактирования");
        var before = await TestClients.TakeAsync(student, test.Id, 1, 0);

        var edited = new SaveTestRequest("Тест после редактирования", "Другое описание", new List<QuestionEditDto>
        {
            new(null, "Совсем другой вопрос?", new List<string> { "Да", "Нет" }, 1)
        });
        var updated = await teacher.PutAsJsonAsync($"/api/tests/{test.Id}", edited);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var after = await student.GetFromJsonAsync<AttemptResultDto>($"/api/attempts/{before.AttemptId}");
        Assert.Equal(before.Correct, after!.Correct);
        Assert.Equal(before.Total, after.Total);
        Assert.Equal(before.Percentage, after.Percentage);
        Assert.Equal("Тест для редактирования", after.TestTitle);
        Assert.Equal(2, after.Review.Count);
        Assert.Equal("Сколько будет два плюс два?", after.Review[0].QuestionText);

        var next = await TestClients.TakeAsync(student, test.Id, 1);
        Assert.Equal(100, next.Percentage);
    }

    [Fact]
    public async Task EditingTestDuringAttempt_ScoresByVersionStudentReceived()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест, изменённый в процессе");
        var started = await TestClients.StartAsync(student, test.Id);
        Assert.Equal(2, started.Test.Questions.Count);

        var edited = new SaveTestRequest("Новая версия", null, new List<QuestionEditDto>
        {
            new(null, "Единственный вопрос?", new List<string> { "А", "Б" }, 0)
        });
        Assert.Equal(HttpStatusCode.OK, (await teacher.PutAsJsonAsync($"/api/tests/{test.Id}", edited)).StatusCode);

        var response = await TestClients.FinishAsync(student, started.AttemptId, 1, 0);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AttemptResultDto>();
        Assert.Equal(2, result!.Total);
        Assert.Equal(2, result.Correct);
    }

    [Fact]
    public async Task StartResponse_DoesNotRevealCorrectAnswers()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест без подсказок");

        var started = await student.PostAsync($"/api/tests/{test.Id}/attempts", null);
        var json = await started.Content.ReadAsStringAsync();
        Assert.DoesNotContain("correct", json, StringComparison.OrdinalIgnoreCase);

        var details = await student.GetStringAsync($"/api/tests/{test.Id}");
        Assert.DoesNotContain("correct", details, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task OtherStudent_CannotReadForeignAttemptResult()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var owner = await TestClients.NewStudentAsync(factory);
        var other = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Чужой результат");
        var result = await TestClients.TakeAsync(owner, test.Id, 1, 0);

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/attempts/{result.AttemptId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await teacher.GetAsync($"/api/attempts/{result.AttemptId}")).StatusCode);
    }
}
