using System.Security.Claims;
using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Models;
using KnowledgeTesting.Api.Services;
using KnowledgeTesting.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeTesting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class AttemptsController : ControllerBase
{
    private readonly AppDbContext db;
    private readonly ILogger<AttemptsController> logger;

    public AttemptsController(AppDbContext db, ILogger<AttemptsController> logger)
    {
        this.db = db;
        this.logger = logger;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("tests/{testId:int}/attempts")]
    public async Task<ActionResult<AttemptResultDto>> Submit(int testId, SubmitAttemptRequest request)
    {
        var test = await db.Tests.Include(item => item.Questions).FirstOrDefaultAsync(item => item.Id == testId);
        if (test is null)
            return NotFound();

        var ordered = test.Questions.OrderBy(question => question.Position).ToList();
        if (request.Answers.Count != ordered.Count)
            return BadRequest(new ProblemDetails
            {
                Title = $"Нужно ответить на все вопросы: ожидалось {ordered.Count}, получено {request.Answers.Count}",
                Status = 400
            });

        TestResult result;
        try
        {
            var session = new TestSession(new DbQuestionBank(ordered));
            foreach (var answer in request.Answers)
                session.SubmitAnswer(answer);
            result = session.GetResult();
        }
        catch (ArgumentOutOfRangeException)
        {
            logger.LogWarning("Attempt rejected: testId={TestId}, userId={UserId}", testId, CurrentUserId);
            return BadRequest(new ProblemDetails { Title = "Выбран несуществующий вариант ответа", Status = 400 });
        }

        var attempt = new AttemptEntity
        {
            UserId = CurrentUserId,
            TestId = test.Id,
            Correct = result.Correct,
            Total = result.Total,
            Percentage = result.Percentage,
            Answers = request.Answers.ToArray()
        };
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync();
        logger.LogInformation("Attempt saved: attemptId={AttemptId}, testId={TestId}, userId={UserId}, correct={Correct}/{Total}",
            attempt.Id, test.Id, attempt.UserId, result.Correct, result.Total);

        var review = ordered
            .Select((question, index) => new AnswerReviewDto(
                question.Id,
                question.Text,
                request.Answers[index],
                question.CorrectOptionIndex,
                request.Answers[index] == question.CorrectOptionIndex))
            .ToList();
        return new AttemptResultDto(attempt.Id, test.Id, test.Title, result.Correct, result.Total, result.Percentage, attempt.FinishedAt, review);
    }

    [HttpGet("attempts/my")]
    public async Task<ActionResult<List<AttemptRowDto>>> GetMine()
    {
        var userId = CurrentUserId;
        return await Rows(db.Attempts.Where(attempt => attempt.UserId == userId));
    }

    [HttpGet("attempts")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<List<AttemptRowDto>>> GetAll()
    {
        return await Rows(db.Attempts);
    }

    [HttpGet("stats")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<List<TestStatsDto>>> GetStats()
    {
        var grouped = await db.Attempts
            .GroupBy(attempt => attempt.TestId)
            .Select(group => new
            {
                TestId = group.Key,
                Attempts = group.Count(),
                Average = group.Average(attempt => attempt.Percentage),
                Best = group.Max(attempt => attempt.Percentage)
            })
            .ToListAsync();
        var titles = await db.Tests.ToDictionaryAsync(test => test.Id, test => test.Title);
        var rows = grouped
            .OrderBy(item => item.TestId)
            .Select(item => new TestStatsDto(item.TestId, titles.GetValueOrDefault(item.TestId, ""), item.Attempts, item.Average, item.Best))
            .ToList();
        return rows;
    }

    private static Task<List<AttemptRowDto>> Rows(IQueryable<AttemptEntity> query)
    {
        return query
            .OrderByDescending(attempt => attempt.FinishedAt)
            .Select(attempt => new AttemptRowDto(
                attempt.Id,
                attempt.TestId,
                attempt.Test!.Title,
                attempt.UserId,
                attempt.User!.FullName,
                attempt.Correct,
                attempt.Total,
                attempt.Percentage,
                attempt.FinishedAt))
            .ToListAsync();
    }
}
