namespace KnowledgeTesting.Desktop.Models;

public record AuthInfo(string Token, int UserId, string Login, string FullName, string Role, DateTime ExpiresAt)
{
    public bool IsTeacher => Role == "Teacher";
    public string RoleText => IsTeacher ? "Преподаватель" : "Студент";
}

public record TestSummary(int Id, string Title, string Description, int QuestionCount)
{
    public string CountText => QuestionCount + " " + Plural.Questions(QuestionCount);
}

public record QuestionInfo(int Id, string Text, List<string> Options);

public record TestDetails(int Id, string Title, string Description, List<QuestionInfo> Questions);

public record QuestionEdit(int? Id, string Text, List<string> Options, int CorrectOptionIndex);

public record TestEdit(int Id, string Title, string Description, List<QuestionEdit> Questions);

public record SaveTestRequest(string Title, string? Description, List<QuestionEdit> Questions);

public record AttemptStart(int AttemptId, TestDetails Test);

public record AnswerReview(int QuestionId, string QuestionText, int SelectedIndex, int CorrectIndex, bool IsCorrect);

public record AttemptResult(
    int AttemptId,
    int TestId,
    string TestTitle,
    int Correct,
    int Total,
    double Percentage,
    DateTime FinishedAt,
    List<AnswerReview> Review);

public record AttemptRow(
    int Id,
    int TestId,
    string TestTitle,
    int UserId,
    string StudentName,
    int Correct,
    int Total,
    double Percentage,
    DateTime FinishedAt)
{
    public string ResultText => $"{Correct} из {Total}";
    public string PercentText => $"{Percentage:0}%";
    public string DateText => FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
}

public record TestStats(int TestId, string Title, int Attempts, double AveragePercentage, double BestPercentage)
{
    public string AverageText => $"{AveragePercentage:0}%";
    public string BestText => $"{BestPercentage:0}%";
    public string AttemptsText => Attempts + " " + Plural.Attempts(Attempts);
}

public static class Plural
{
    public static string Questions(int count) => Pick(count, "вопрос", "вопроса", "вопросов");

    public static string Attempts(int count) => Pick(count, "попытка", "попытки", "попыток");

    private static string Pick(int count, string one, string few, string many)
    {
        var last = count % 10;
        var lastTwo = count % 100;
        if (lastTwo is >= 11 and <= 14)
            return many;
        if (last == 1)
            return one;
        if (last is >= 2 and <= 4)
            return few;
        return many;
    }
}
