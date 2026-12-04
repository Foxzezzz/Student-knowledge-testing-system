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
