using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KnowledgeTesting.Desktop.Models;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class TestRunView : UserControl
{
    private readonly TestDetails test;
    private readonly int attemptId;
    private readonly List<int> answers = new();
    private int index;
    private int selected = -1;

    public TestRunView(TestDetails test, int attemptId)
    {
        InitializeComponent();
        this.test = test;
        this.attemptId = attemptId;
        TestTitleText.Text = test.Title;
        ShowQuestion();
        Loaded += (_, _) => Focus();
    }

    public event Action<AttemptResult>? Finished;
    public event Action? Cancelled;

    private void ShowQuestion()
    {
        var question = test.Questions[index];
        selected = -1;
        QuestionText.Text = question.Text;
        ProgressText.Text = $"{index + 1} / {test.Questions.Count}";
        Progress.Maximum = test.Questions.Count;
        Progress.Value = index;
        NextButton.Content = index == test.Questions.Count - 1 ? "Завершить" : "Дальше";
        ErrorText.Visibility = Visibility.Collapsed;
        HintText.Visibility = Visibility.Visible;

        OptionsPanel.Children.Clear();
        for (var i = 0; i < question.Options.Count; i++)
        {
            var optionIndex = i;
            var button = new RadioButton
            {
                Content = new TextBlock { Text = question.Options[i], TextWrapping = TextWrapping.Wrap },
                Tag = (i + 1).ToString(),
                GroupName = "Options",
                Style = (Style)FindResource("OptionRow")
            };
            button.Checked += (_, _) => selected = optionIndex;
            OptionsPanel.Children.Add(button);
        }
    }

    private void SelectOption(int optionIndex)
    {
        if (optionIndex >= 0 && optionIndex < OptionsPanel.Children.Count)
            ((RadioButton)OptionsPanel.Children[optionIndex]).IsChecked = true;
    }

    private void UserControl_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key >= Key.D1 && e.Key <= Key.D9)
        {
            SelectOption(e.Key - Key.D1);
            e.Handled = true;
        }
        else if (e.Key >= Key.NumPad1 && e.Key <= Key.NumPad9)
        {
            SelectOption(e.Key - Key.NumPad1);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && NextButton.IsEnabled)
        {
            NextButton_Click(sender, e);
            e.Handled = true;
        }
    }

    private async void NextButton_Click(object sender, RoutedEventArgs e)
    {
        if (selected < 0)
        {
            ShowError("Выберите вариант ответа");
            return;
        }

        answers.Add(selected);
        if (index < test.Questions.Count - 1)
        {
            index++;
            ShowQuestion();
            return;
        }

        NextButton.IsEnabled = false;
        try
        {
            var result = await App.Api.FinishAttemptAsync(attemptId, answers);
            Finished?.Invoke(result);
        }
        catch (ApiException ex)
        {
            answers.RemoveAt(answers.Count - 1);
            ShowError(ex.Message);
            NextButton.IsEnabled = true;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show("Прервать тест? Ответы не будут сохранены.", "Выход из теста",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer == MessageBoxResult.Yes)
            Cancelled?.Invoke();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
        HintText.Visibility = Visibility.Collapsed;
    }
}
