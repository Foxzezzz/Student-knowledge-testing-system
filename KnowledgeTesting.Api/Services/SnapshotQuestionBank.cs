using KnowledgeTesting.Core;

namespace KnowledgeTesting.Api.Services;

/// <summary>Банк вопросов, построенный по копии вопросов, сохранённой при начале попытки.</summary>
public sealed class SnapshotQuestionBank : IQuestionBank
{
    private readonly IReadOnlyList<Question> questions;

    public SnapshotQuestionBank(IEnumerable<QuestionSnapshot> snapshots)
    {
        questions = snapshots
            .Select(item => new Question(item.Id.ToString(), item.Text, item.Options, item.CorrectOptionIndex))
            .ToList();
    }

    public IReadOnlyList<Question> GetQuestions() => questions;
}
