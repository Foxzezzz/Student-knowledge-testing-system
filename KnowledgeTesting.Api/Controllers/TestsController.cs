using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Models;
using KnowledgeTesting.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeTesting.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tests")]
public class TestsController : ControllerBase
{
    private readonly AppDbContext db;
    private readonly ILogger<TestsController> logger;

    public TestsController(AppDbContext db, ILogger<TestsController> logger)
    {
        this.db = db;
        this.logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<TestSummaryDto>>> GetAll()
    {
        var list = await db.Tests
            .Where(test => !test.IsArchived)
            .OrderBy(test => test.Id)
            .Select(test => new TestSummaryDto(test.Id, test.Title, test.Description, test.Questions.Count))
            .ToListAsync();
        return list;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TestDto>> Get(int id)
    {
        var test = await db.Tests.Include(item => item.Questions).FirstOrDefaultAsync(item => item.Id == id && !item.IsArchived);
        if (test is null)
            return NotFound();

        var questions = test.Questions
            .OrderBy(question => question.Position)
            .Select(question => new QuestionDto(question.Id, question.Text, question.Options))
            .ToList();
        return new TestDto(test.Id, test.Title, test.Description, questions);
    }

    [HttpGet("{id:int}/edit")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<TestEditDto>> GetForEdit(int id)
    {
        var test = await db.Tests.Include(item => item.Questions).FirstOrDefaultAsync(item => item.Id == id && !item.IsArchived);
        if (test is null)
            return NotFound();

        var questions = test.Questions
            .OrderBy(question => question.Position)
            .Select(question => new QuestionEditDto(question.Id, question.Text, question.Options.ToList(), question.CorrectOptionIndex))
            .ToList();
        return new TestEditDto(test.Id, test.Title, test.Description, questions);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<TestSummaryDto>> Create(SaveTestRequest request)
    {
        var error = InputValidation.ValidateTest(request);
        if (error is not null)
            return BadRequest(new ProblemDetails { Title = error, Status = 400 });

        var test = new TestEntity();
        Apply(test, request);
        db.Tests.Add(test);
        await db.SaveChangesAsync();
        logger.LogInformation("Test created: testId={TestId}, questions={Count}", test.Id, test.Questions.Count);
        return CreatedAtAction(nameof(Get), new { id = test.Id },
            new TestSummaryDto(test.Id, test.Title, test.Description, test.Questions.Count));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<ActionResult<TestSummaryDto>> Update(int id, SaveTestRequest request)
    {
        var error = InputValidation.ValidateTest(request);
        if (error is not null)
            return BadRequest(new ProblemDetails { Title = error, Status = 400 });

        var test = await db.Tests.Include(item => item.Questions).FirstOrDefaultAsync(item => item.Id == id && !item.IsArchived);
        if (test is null)
            return NotFound();

        // Попытки хранят собственную копию вопросов, поэтому прежние вопросы можно заменить без потери истории.
        db.Questions.RemoveRange(test.Questions);
        test.Questions = new List<QuestionEntity>();
        Apply(test, request);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new ProblemDetails { Title = "Тест уже изменён другим пользователем. Обновите страницу.", Status = 409 });
        }

        logger.LogInformation("Test updated: testId={TestId}, questions={Count}", test.Id, test.Questions.Count);
        return new TestSummaryDto(test.Id, test.Title, test.Description, test.Questions.Count);
    }

    /// <summary>Удаление теста архивирует его: результаты студентов остаются доступны.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Teacher)]
    public async Task<IActionResult> Delete(int id)
    {
        var test = await db.Tests.FirstOrDefaultAsync(item => item.Id == id && !item.IsArchived);
        if (test is null)
            return NotFound();

        test.IsArchived = true;
        await db.SaveChangesAsync();
        logger.LogInformation("Test archived: testId={TestId}", id);
        return NoContent();
    }

    private static void Apply(TestEntity test, SaveTestRequest request)
    {
        test.Title = request.Title.Trim();
        test.Description = request.Description?.Trim() ?? "";
        var position = 1;
        foreach (var item in request.Questions)
        {
            test.Questions.Add(new QuestionEntity
            {
                Position = position++,
                Text = item.Text.Trim(),
                Options = item.Options.Select(option => option.Trim()).ToArray(),
                CorrectOptionIndex = item.CorrectOptionIndex!.Value
            });
        }
    }
}
