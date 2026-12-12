using System.Text.Json;
using KnowledgeTesting.Api.Data;

namespace KnowledgeTesting.Api.Services;

public sealed record QuestionSnapshot(int Id, string Text, List<string> Options, int CorrectOptionIndex);

/// <summary>Сохраняет вопросы теста в момент начала попытки, чтобы последующие изменения теста не влияли на попытку.</summary>
public static class QuestionSnapshots
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static string Serialize(IEnumerable<QuestionEntity> questions)
    {
        var items = questions
            .OrderBy(question => question.Position)
            .Select(question => new QuestionSnapshot(question.Id, question.Text, question.Options.ToList(), question.CorrectOptionIndex))
            .ToList();
        return JsonSerializer.Serialize(items, JsonOptions);
    }

    public static List<QuestionSnapshot> Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new List<QuestionSnapshot>();
        return JsonSerializer.Deserialize<List<QuestionSnapshot>>(json, JsonOptions) ?? new List<QuestionSnapshot>();
    }
}
