using KnowledgeTesting.Api.Data;
using KnowledgeTesting.Api.Services;
using KnowledgeTesting.Core;
using Xunit;

namespace KnowledgeTesting.Tests;

public class SnapshotTests
{
    private static QuestionEntity[] Entities() => new[]
    {
        new QuestionEntity { Id = 12, Position = 2, Text = "Второй", Options = new[] { "а", "б" }, CorrectOptionIndex = 0 },
        new QuestionEntity { Id = 11, Position = 1, Text = "Первый", Options = new[] { "да", "нет", "может быть" }, CorrectOptionIndex = 2 }
    };

    [Fact]
    public void Snapshot_RoundTripKeepsOrderTextOptionsAndCorrectIndex()
    {
        var restored = QuestionSnapshots.Deserialize(QuestionSnapshots.Serialize(Entities()));
        Assert.Equal(new[] { 11, 12 }, restored.Select(item => item.Id));
        Assert.Equal("Первый", restored[0].Text);
        Assert.Equal(new[] { "да", "нет", "может быть" }, restored[0].Options);
        Assert.Equal(2, restored[0].CorrectOptionIndex);
    }

    [Fact]
    public void Snapshot_IsIndependentOfLaterChangesToEntities()
    {
        var entities = Entities();
        var json = QuestionSnapshots.Serialize(entities);
        entities[0].Text = "Изменено";
        entities[0].CorrectOptionIndex = 1;
        Assert.Equal("Второй", QuestionSnapshots.Deserialize(json)[1].Text);
        Assert.Equal(0, QuestionSnapshots.Deserialize(json)[1].CorrectOptionIndex);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    public void Deserialize_EmptyInput_GivesEmptyList(string json)
    {
        Assert.Empty(QuestionSnapshots.Deserialize(json));
    }

    [Fact]
    public void SnapshotBank_FeedsTestSession()
    {
        var snapshots = QuestionSnapshots.Deserialize(QuestionSnapshots.Serialize(Entities()));
        var session = new TestSession(new SnapshotQuestionBank(snapshots));
        session.SubmitAnswer(2);
        session.SubmitAnswer(1);
        var result = session.GetResult();
        Assert.Equal(1, result.Correct);
        Assert.Equal(2, result.Total);
    }
}
