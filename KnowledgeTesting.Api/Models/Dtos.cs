using System.ComponentModel.DataAnnotations;

namespace KnowledgeTesting.Api.Models;

public record LoginRequest(
    [Required, StringLength(50)] string Login,
    [Required, StringLength(100)] string Password);

public record RegisterRequest(
    [Required, StringLength(50, MinimumLength = 3)] string Login,
    [Required, StringLength(120, MinimumLength = 3)] string FullName,
    [Required, StringLength(100, MinimumLength = 6)] string Password);

public record AuthResponse(string Token, int UserId, string Login, string FullName, string Role, DateTime ExpiresAt);

public record TestSummaryDto(int Id, string Title, string Description, int QuestionCount);

public record QuestionDto(int Id, string Text, IReadOnlyList<string> Options);

public record TestDto(int Id, string Title, string Description, IReadOnlyList<QuestionDto> Questions);

public record QuestionEditDto(
    int? Id,
    [Required, StringLength(500)] string Text,
    [Required, MinLength(2)] List<string> Options,
    int CorrectOptionIndex);

public record TestEditDto(
    int Id,
    string Title,
    string Description,
    IReadOnlyList<QuestionEditDto> Questions);

public record SaveTestRequest(
    [Required, StringLength(150, MinimumLength = 3)] string Title,
    [StringLength(500)] string? Description,
    [Required, MinLength(1)] List<QuestionEditDto> Questions);

public record SubmitAttemptRequest([Required] List<int> Answers);

public record AnswerReviewDto(int QuestionId, string QuestionText, int SelectedIndex, int CorrectIndex, bool IsCorrect);

public record AttemptResultDto(
    int AttemptId,
    int TestId,
    string TestTitle,
    int Correct,
    int Total,
    double Percentage,
    DateTime FinishedAt,
    IReadOnlyList<AnswerReviewDto> Review);

public record AttemptRowDto(
    int Id,
    int TestId,
    string TestTitle,
    int UserId,
    string StudentName,
    int Correct,
    int Total,
    double Percentage,
    DateTime FinishedAt);

public record TestStatsDto(int TestId, string Title, int Attempts, double AveragePercentage, double BestPercentage);
