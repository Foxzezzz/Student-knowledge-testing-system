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

    /// <summary>Начинает попытку: сервер сохраняет копию вопросов теста и возвращает их без правильных ответов.</summary>
    [HttpPost("tests/{testId:int}/attempts")]
    [Authorize(Roles = Roles.Student)]
    public async Task<ActionResult<AttemptStartDto>> Start(int testId)
    {
        var test = await db.Tests.Include(item => item.Questions)
            .FirstOrDefaultAsync(item => item.Id == testId && !item.IsArchived);
        if (test is null)
            return NotFound();
        if (test.Questions.Count == 0)
            return Conflict(new ProblemDetails { Title = "В тесте пока нет вопросов", Status = 409 });

        var attempt = new AttemptEntity
        {
            UserId = CurrentUserId,
            TestId = test.Id,
            TestTitle = test.Title,
            QuestionsJson = QuestionSnapshots.Serialize(test.Questions),
            StartedAt = DateTime.UtcNow,
            IsFinished = false
        };
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync();
        logger.LogInformation("Attempt started: attemptId={AttemptId}, testId={TestId}, userId={UserId}", attempt.Id, test.Id, attempt.UserId);

        var questions = QuestionSnapshots.Deserialize(attempt.QuestionsJson)
            .Select(question => new QuestionDto(question.Id, question.Text, question.Options))
            .ToList();
        return new AttemptStartDto(attempt.Id, new TestDto(test.Id, test.Title, test.Description, questions));
    }

    /// <summary>Завершает попытку. Повторный запрос возвращает уже сохранённый результат и не создаёт дубликат.</summary>
    [HttpPost("attempts/{attemptId:int}/finish")]
    [Authorize(Roles = Roles.Student)]
    public async Task<ActionResult<AttemptResultDto>> Finish(int attemptId, SubmitAttemptRequest request)
    {
        var userId = CurrentUserId;
        var attempt = await db.Attempts.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == attemptId && item.UserId == userId);
        if (attempt is null)
            return NotFound();
        if (attempt.IsFinished)
            return BuildResult(attempt);

        var questions = QuestionSnapshots.Deserialize(attempt.QuestionsJson);
        if (request.Answers is null || request.Answers.Count != questions.Count)
            return BadRequest(new ProblemDetails
            {
                Title = $"Нужно ответить на все вопросы: ожидалось {questions.Count}, получено {request.Answers?.Count ?? 0}",
                Status = 400
            });

        TestResult result;
        try
        {
            var bank = new SnapshotQuestionBank(questions);
            var session = new TestSession(bank);
            foreach (var answer in request.Answers)
                session.SubmitAnswer(answer);
            result = session.GetResult();
        }
        catch (ArgumentOutOfRangeException)
        {
            logger.LogWarning("Attempt rejected: attemptId={AttemptId}, userId={UserId}", attemptId, userId);
            return BadRequest(new ProblemDetails { Title = "Выбран несуществующий вариант ответа", Status = 400 });
        }

        var answers = request.Answers.ToArray();
        var finishedAt = (DateTime?)DateTime.UtcNow;
        // Условное обновление: из нескольких одновременных запросов результат сохранит только один.
        var updated = await db.Attempts
            .Where(item => item.Id == attemptId && item.UserId == userId && !item.IsFinished)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.IsFinished, true)
                .SetProperty(item => item.FinishedAt, finishedAt)
                .SetProperty(item => item.Correct, result.Correct)
                .SetProperty(item => item.Total, result.Total)
                .SetProperty(item => item.Percentage, result.Percentage)
                .SetProperty(item => item.Answers, answers));
        if (updated > 0)
            logger.LogInformation("Attempt finished: attemptId={AttemptId}, testId={TestId}, userId={UserId}, correct={Correct}/{Total}",
                attemptId, attempt.TestId, userId, result.Correct, result.Total);

        var saved = await db.Attempts.AsNoTracking().FirstAsync(item => item.Id == attemptId);
        return BuildResult(saved);
    }

    /// <summary>Результат завершённой попытки: вопросы и варианты берутся из копии, сохранённой при старте.</summary>
    [HttpGet("attempts/{attemptId:int}")]
    public async Task<ActionResult<AttemptResultDto>> GetResult(int attemptId)
    {
        var attempt = await db.Attempts.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == attemptId && item.IsFinished);
        if (attempt is null)
            return NotFound();
        if (attempt.UserId != CurrentUserId && !User.IsInRole(Roles.Teacher))
            return NotFound();
        return BuildResult(attempt);
    }

    [HttpGet("attempts/my")]
    public async Task<ActionResult<List<AttemptRowDto>>> GetMine()
    {
        var userId = CurrentUserId;
        return await Rows(db.Attempts.Where(attempt => attempt.IsFinished && attempt.UserId == userId));
    }

    [HttpGet("attempts")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<List<AttemptRowDto>>> GetAll()
    {
        return await Rows(db.Attempts.Where(attempt => attempt.IsFinished));
    }

    [HttpGet("stats")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<List<TestStatsDto>>> GetStats()
    {
        var grouped = await db.Attempts
            .Where(attempt => attempt.IsFinished)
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

    private static AttemptResultDto BuildResult(AttemptEntity attempt)
    {
        var questions = QuestionSnapshots.Deserialize(attempt.QuestionsJson);
        var count = Math.Min(questions.Count, attempt.Answers.Length);
        var review = new List<AnswerReviewDto>(count);
        for (var i = 0; i < count; i++)
        {
            var question = questions[i];
            review.Add(new AnswerReviewDto(
                question.Id,
                question.Text,
                question.Options,
                attempt.Answers[i],
                question.CorrectOptionIndex,
                attempt.Answers[i] == question.CorrectOptionIndex));
        }

        return new AttemptResultDto(
            attempt.Id,
            attempt.TestId,
            attempt.TestTitle,
            attempt.Correct,
            attempt.Total,
            attempt.Percentage,
            attempt.FinishedAt ?? attempt.StartedAt,
            review);
    }

    private static Task<List<AttemptRowDto>> Rows(IQueryable<AttemptEntity> query)
    {
        return query
            .OrderByDescending(attempt => attempt.FinishedAt)
            .Select(attempt => new AttemptRowDto(
                attempt.Id,
                attempt.TestId,
                attempt.TestTitle,
                attempt.UserId,
                attempt.User!.FullName,
                attempt.Correct,
                attempt.Total,
                attempt.Percentage,
                attempt.FinishedAt ?? attempt.StartedAt))
            .ToListAsync();
    }
}
