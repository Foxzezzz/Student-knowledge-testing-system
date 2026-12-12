using System.ComponentModel.DataAnnotations;

namespace KnowledgeTesting.Api.Models;

public record LoginRequest([Required] string Login, [Required] string Password);

public record RegisterRequest([Required] string Login, [Required] string FullName, [Required] string Password);

public record AuthResponse(string Token, int UserId, string Login, string FullName, string Role, DateTime ExpiresAt);

public record TestSummaryDto(int Id, string Title, string Description, int QuestionCount);

public record QuestionDto(int Id, string Text, IReadOnlyList<string> Options);

public record TestDto(int Id, string Title, string Description, IReadOnlyList<QuestionDto> Questions);

public record QuestionEditDto(
    int? Id,
    [Required] string Text,
    [Required] List<string> Options,
    [Required] int? CorrectOptionIndex);

public record TestEditDto(
    int Id,
    string Title,
    string Description,
    IReadOnlyList<QuestionEditDto> Questions);

public record SaveTestRequest(
    [Required] string Title,
    string? Description,
    [Required] List<QuestionEditDto> Questions);

public record AttemptStartDto(int AttemptId, TestDto Test);

public record SubmitAttemptRequest([Required] List<int> Answers);

public record AnswerReviewDto(
    int QuestionId,
    string QuestionText,
    IReadOnlyList<string> Options,
    int SelectedIndex,
    int CorrectIndex,
    bool IsCorrect);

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
