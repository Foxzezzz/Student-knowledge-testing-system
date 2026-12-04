using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KnowledgeTesting.Desktop.Models;

namespace KnowledgeTesting.Desktop.Views;

public partial class ResultView : UserControl
{
    internal sealed record ReviewRow(string Question, string Detail, Brush Dot);

    public ResultView(TestDetails test, AttemptResult result)
    {
        InitializeComponent();
        TestTitleText.Text = test.Title;
        PercentText.Text = $"{result.Percentage:0}%";
        CountText.Text = $"{result.Correct} из {result.Total} " + Plural.Questions(result.Total);
        GradeText.Text = GradeFor(result.Percentage).ToString();

        var positive = (Brush)FindResource("PositiveBrush");
        var negative = (Brush)FindResource("NegativeBrush");
        var rows = new List<ReviewRow>();
        for (var i = 0; i < result.Review.Count; i++)
        {
            var item = result.Review[i];
            var options = test.Questions[i].Options;
            var detail = item.IsCorrect
                ? options[item.CorrectIndex]
                : $"Ваш ответ: {options[item.SelectedIndex]}. Верно: {options[item.CorrectIndex]}";
            rows.Add(new ReviewRow($"{i + 1}. {item.QuestionText}", detail, item.IsCorrect ? positive : negative));
        }

        ReviewList.ItemsSource = rows;
    }

    public event Action? Closed;

    private static int GradeFor(double percentage) => percentage switch
    {
        >= 90 => 5,
        >= 75 => 4,
        >= 60 => 3,
        _ => 2
    };

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Closed?.Invoke();
}
