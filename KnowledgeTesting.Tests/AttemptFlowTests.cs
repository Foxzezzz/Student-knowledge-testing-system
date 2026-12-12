using System.Net;
using System.Net.Http.Json;
using KnowledgeTesting.Api.Models;
using Xunit;

namespace KnowledgeTesting.Tests;

/// <summary>Серверное состояние попытки: уникальный идентификатор, владелец, повторная отправка.</summary>
[Collection("Api")]
public class AttemptFlowTests
{
    private readonly ApiFactory factory;

    public AttemptFlowTests(ApiFactory factory)
    {
        this.factory = factory;
    }

    [Fact]
    public async Task EachStart_CreatesAttemptWithOwnId()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Тест с двумя попытками");

        var first = await TestClients.StartAsync(student, test.Id);
        var second = await TestClients.StartAsync(student, test.Id);
        Assert.NotEqual(first.AttemptId, second.AttemptId);
    }

    [Fact]
    public async Task RepeatedFinish_ReturnsSameResultAndDoesNotDuplicate()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Повторная отправка");
        var started = await TestClients.StartAsync(student, test.Id);

        var first = await TestClients.FinishAsync(student, started.AttemptId, 1, 0);
        var second = await TestClients.FinishAsync(student, started.AttemptId, 0, 1);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var firstResult = await first.Content.ReadFromJsonAsync<AttemptResultDto>();
        var secondResult = await second.Content.ReadFromJsonAsync<AttemptResultDto>();
        Assert.Equal(firstResult!.AttemptId, secondResult!.AttemptId);
        Assert.Equal(2, secondResult.Correct);

        var mine = await student.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts/my");
        Assert.Single(mine!, item => item.TestId == test.Id);
    }

    [Fact]
    public async Task ParallelFinish_SavesSingleResult()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Параллельная отправка");
        var started = await TestClients.StartAsync(student, test.Id);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => TestClients.FinishAsync(student, started.AttemptId, 1, 0)));
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));

        var mine = await student.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts/my");
        Assert.Single(mine!, item => item.TestId == test.Id);
    }

    [Fact]
    public async Task ForeignAttempt_CannotBeFinished()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var owner = await TestClients.NewStudentAsync(factory);
        var intruder = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Чужая попытка");
        var started = await TestClients.StartAsync(owner, test.Id);

        var response = await TestClients.FinishAsync(intruder, started.AttemptId, 1, 0);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var ownerResponse = await TestClients.FinishAsync(owner, started.AttemptId, 1, 0);
        Assert.Equal(HttpStatusCode.OK, ownerResponse.StatusCode);
    }

    [Fact]
    public async Task UnfinishedAttempt_IsNotListedInResults()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var student = await TestClients.NewStudentAsync(factory);
        var test = await TestClients.CreateTestAsync(teacher, "Незавершённая попытка");
        await TestClients.StartAsync(student, test.Id);

        var mine = await student.GetFromJsonAsync<List<AttemptRowDto>>("/api/attempts/my");
        Assert.Empty(mine!);
    }

    [Fact]
    public async Task Teacher_CannotStartOrFinishStudentAttempts()
    {
        var teacher = await TestClients.TeacherAsync(factory);
        var start = await teacher.PostAsync("/api/tests/1/attempts", null);
        Assert.Equal(HttpStatusCode.Forbidden, start.StatusCode);

        var finish = await TestClients.FinishAsync(teacher, 1, 0);
        Assert.Equal(HttpStatusCode.Forbidden, finish.StatusCode);
    }
}
