namespace KnowledgeTesting.Api.Data;

public static class Roles
{
    public const string Student = "Student";
    public const string Teacher = "Teacher";
}

public class UserEntity
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string FullName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Student;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<AttemptEntity> Attempts { get; set; } = new();
}

public class TestEntity
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Архивный тест не отображается и недоступен для прохождения, но его результаты сохраняются.</summary>
    public bool IsArchived { get; set; }

    public List<QuestionEntity> Questions { get; set; } = new();
}

public class QuestionEntity
{
    public int Id { get; set; }
    public int TestId { get; set; }
    public TestEntity? Test { get; set; }
    public int Position { get; set; }
    public string Text { get; set; } = "";
    public string[] Options { get; set; } = Array.Empty<string>();
    public int CorrectOptionIndex { get; set; }
}

public class AttemptEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public UserEntity? User { get; set; }
    public int TestId { get; set; }
    public TestEntity? Test { get; set; }

    /// <summary>Название теста на момент начала попытки.</summary>
    public string TestTitle { get; set; } = "";

    /// <summary>Копия вопросов теста (JSON), по которой проверяется и отображается попытка.</summary>
    public string QuestionsJson { get; set; } = "[]";

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public bool IsFinished { get; set; }
    public int Correct { get; set; }
    public int Total { get; set; }
    public double Percentage { get; set; }
    public int[] Answers { get; set; } = Array.Empty<int>();
}
