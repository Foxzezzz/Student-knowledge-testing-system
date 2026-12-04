using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Services;
using Xunit;

namespace KnowledgeTesting.Tests;

public class ServicesTests
{
    [Fact]
    public void PasswordHasher_VerifiesCorrectPassword()
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash("Secret#1");
        Assert.True(hasher.Verify("Secret#1", hash));
    }

    [Fact]
    public void PasswordHasher_RejectsWrongPassword()
    {
        var hasher = new PasswordHasher();
        Assert.False(hasher.Verify("Other#1", hasher.Hash("Secret#1")));
    }

    [Fact]
    public void PasswordHasher_ProducesDifferentHashesForSamePassword()
    {
        var hasher = new PasswordHasher();
        Assert.NotEqual(hasher.Hash("Secret#1"), hasher.Hash("Secret#1"));
    }

    [Fact]
    public void PasswordHasher_RejectsBrokenHash()
    {
        Assert.False(new PasswordHasher().Verify("Secret#1", "broken"));
    }

    [Fact]
    public void DbQuestionBank_ReturnsQuestionsInPositionOrder()
    {
        var entities = new[]
        {
            new QuestionEntity { Id = 2, Position = 2, Text = "Второй", Options = new[] { "а", "б" }, CorrectOptionIndex = 1 },
            new QuestionEntity { Id = 1, Position = 1, Text = "Первый", Options = new[] { "а", "б" }, CorrectOptionIndex = 0 }
        };
        var questions = new DbQuestionBank(entities).GetQuestions();
        Assert.Equal(new[] { "1", "2" }, questions.Select(question => question.Id));
    }

    [Fact]
    public void TokenService_CreatesTokenWithFutureExpiration()
    {
        var service = new TokenService(new JwtSettings { Key = "unit-test-key-0123456789abcdef-0123" });
        var user = new UserEntity { Id = 7, Login = "anna", Role = Roles.Student };
        var (token, expires) = service.Create(user);
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expires > DateTime.UtcNow);
    }
}
