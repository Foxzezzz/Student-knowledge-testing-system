# Приложения

## Приложение А. Архитектура

![Архитектура](../images/d01-architecture.png)

![Варианты использования](../images/d03-usecases.png)

![Последовательность](../images/d04-sequence.png)

## Приложение Б. Схема базы данных

![Схема БД](../images/d02-er.png)

![Описание таблиц](../images/t02-psql-schema.png)

## Приложение В. Спецификация API

| Метод | Путь | Роль | Успех | Ошибки |
|---|---|---|---|---|
| POST | `/api/auth/login` | любая | 200 | 400, 401 |
| POST | `/api/auth/register` | любая | 200 | 400, 409 |
| GET | `/api/tests` | вход | 200 | 401 |
| GET | `/api/tests/{id}` | вход | 200 | 401, 404 |
| GET | `/api/tests/{id}/edit` | преподаватель | 200 | 401, 403, 404 |
| POST | `/api/tests` | преподаватель | 201 | 400, 401, 403 |
| PUT | `/api/tests/{id}` | преподаватель | 200 | 400, 401, 403, 404 |
| DELETE | `/api/tests/{id}` | преподаватель | 204 | 401, 403, 404 |
| POST | `/api/tests/{id}/attempts` | вход | 200 | 400, 401, 404 |
| GET | `/api/attempts/my` | вход | 200 | 401 |
| GET | `/api/attempts` | преподаватель | 200 | 401, 403 |
| GET | `/api/stats` | преподаватель | 200 | 401, 403 |
| GET | `/health` | без входа | 200 | — |

Полное описание: `docs/contracts.md`; машиночитаемое: `GET /openapi/v1.json`.

## Приложение Г. Dockerfile и docker-compose

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY KnowledgeTesting.Core/KnowledgeTesting.Core.csproj KnowledgeTesting.Core/
COPY KnowledgeTesting.Api/KnowledgeTesting.Api.csproj KnowledgeTesting.Api/
RUN dotnet restore KnowledgeTesting.Api/KnowledgeTesting.Api.csproj
COPY KnowledgeTesting.Core/ KnowledgeTesting.Core/
COPY KnowledgeTesting.Api/ KnowledgeTesting.Api/
RUN dotnet publish KnowledgeTesting.Api/KnowledgeTesting.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "KnowledgeTesting.Api.dll"]
```

```yaml
services:
  db:
    image: postgres:16-alpine
    restart: unless-stopped
    environment:
      POSTGRES_DB: knowledge_testing
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?Укажите POSTGRES_PASSWORD в файле .env}
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres -d knowledge_testing"]
      interval: 5s
      timeout: 3s
      retries: 10

  api:
    build: .
    restart: unless-stopped
    depends_on:
      db:
        condition: service_healthy
    environment:
      ConnectionStrings__Default: Host=db;Port=5432;Database=knowledge_testing;Username=postgres;Password=${POSTGRES_PASSWORD}
      Jwt__Key: ${JWT_KEY:?Укажите JWT_KEY в файле .env}
      Seed__Teacher__Login: ${SEED_TEACHER_LOGIN:-}
      Seed__Teacher__Password: ${SEED_TEACHER_PASSWORD:-}
      Seed__Teacher__FullName: ${SEED_TEACHER_NAME:-Преподаватель}
      Seed__Student__Login: ${SEED_STUDENT_LOGIN:-}
      Seed__Student__Password: ${SEED_STUDENT_PASSWORD:-}
      Seed__Student__FullName: ${SEED_STUDENT_NAME:-Студент}
    ports:
      - "5080:8080"
    healthcheck:
      test: ["CMD", "curl", "-fsS", "http://localhost:8080/health"]
      interval: 10s
      timeout: 3s
      retries: 5

volumes:
  pgdata:
```

```ini
POSTGRES_PASSWORD=замените_на_свой_пароль
JWT_KEY=замените_на_случайную_строку_не_короче_32_символов
SEED_TEACHER_LOGIN=teacher
SEED_TEACHER_PASSWORD=Teacher#2026
SEED_TEACHER_NAME=Иванова Мария Сергеевна
SEED_STUDENT_LOGIN=student
SEED_STUDENT_PASSWORD=Student#2026
SEED_STUDENT_NAME=Петров Алексей
```

## Приложение Д. Дополнительные результаты тестирования

![dotnet test](../images/t01-dotnet-test.png)

![Попытки](../images/t03-psql-attempts.png)

![Ошибка входа](../images/02-login-error.png)

![Регистрация](../images/03-register.png)

## Приложение Е. Граф Git

![git log --graph](../images/t04-git-graph.png)

## Приложение Ж. Дополнительные листинги

### Ядро: TestSession

```csharp
using System.Diagnostics;

namespace KnowledgeTesting.Core;

public sealed class TestSession
{
    private readonly Question[] questions;
    private int answered;
    private int correct;

    public TestSession(IQuestionBank bank)
    {
        ArgumentNullException.ThrowIfNull(bank);
        var source = bank.GetQuestions() ?? throw new ArgumentException("Банк не вернул список вопросов.", nameof(bank));
        questions = source.ToArray();
        if (questions.Length == 0 || questions.Any(question => question is null))
            throw new ArgumentException("Банк должен содержать вопросы.", nameof(bank));
        if (questions.Select(question => question.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != questions.Length)
            throw new ArgumentException("Идентификаторы вопросов должны быть уникальны.", nameof(bank));
        Trace.TraceInformation("Test started: questionCount={0}", questions.Length);
    }

    public int Total => questions.Length;
    public int Answered => answered;
    public bool IsComplete => answered == Total;
    public Question? CurrentQuestion => IsComplete ? null : questions[answered];

    public AnswerProgress SubmitAnswer(int optionIndex)
    {
        if (IsComplete)
            throw new InvalidOperationException("Тест уже завершён.");
        var question = questions[answered];
        if (optionIndex < 0 || optionIndex >= question.Options.Count)
            throw new ArgumentOutOfRangeException(nameof(optionIndex), "Выберите существующий вариант ответа.");
        var isCorrect = optionIndex == question.CorrectOptionIndex;
        if (isCorrect)
            correct++;
        answered++;
        Trace.TraceInformation("Answer accepted: questionId={0}, answered={1}, correct={2}", question.Id, answered, isCorrect);
        return new AnswerProgress(answered, IsComplete);
    }

    public TestResult GetResult()
    {
        if (!IsComplete)
            throw new InvalidOperationException("Результат доступен после ответа на все вопросы.");
        return new TestResult(correct, Total, 100.0 * correct / Total);
    }
}
```

### Банк вопросов из базы

```csharp
using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Core;

namespace KnowledgeTesting.Api.Services;

public sealed class DbQuestionBank : IQuestionBank
{
    private readonly IReadOnlyList<Question> questions;

    public DbQuestionBank(IEnumerable<QuestionEntity> entities)
    {
        questions = entities
            .OrderBy(entity => entity.Position)
            .Select(entity => new Question(entity.Id.ToString(), entity.Text, entity.Options, entity.CorrectOptionIndex))
            .ToList();
    }

    public IReadOnlyList<Question> GetQuestions() => questions;
}
```

### Хэширование паролей

```csharp
using System.Security.Cryptography;

namespace KnowledgeTesting.Api.Services;

public class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(key)}";
    }

    public bool Verify(string password, string hash)
    {
        var parts = hash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
            return false;
        var salt = Convert.FromBase64String(parts[1]);
        var expected = Convert.FromBase64String(parts[2]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
```

### Приём попытки

```csharp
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

```
