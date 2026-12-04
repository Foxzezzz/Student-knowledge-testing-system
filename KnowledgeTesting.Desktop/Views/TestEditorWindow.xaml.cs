using System.Collections.ObjectModel;
using System.Windows;
using KnowledgeTesting.Desktop.Models;
using KnowledgeTesting.Desktop.Services;

namespace KnowledgeTesting.Desktop.Views;

public partial class TestEditorWindow : Window
{
    private readonly int? testId;
    private readonly ObservableCollection<QuestionVm> questions = new();

    public TestEditorWindow(TestEdit? edit)
    {
        InitializeComponent();
        testId = edit?.Id;
        HeaderText.Text = edit is null ? "Новый тест" : "Редактирование теста";
        QuestionsList.ItemsSource = questions;

        if (edit is null)
        {
            AddQuestion();
            return;
        }

        TitleBox.Text = edit.Title;
        DescriptionBox.Text = edit.Description;
        foreach (var item in edit.Questions)
        {
            var question = new QuestionVm(questions.Count + 1, item.Text);
            for (var i = 0; i < item.Options.Count; i++)
                question.AddOption(item.Options[i], i == item.CorrectOptionIndex);
            questions.Add(question);
        }
    }

    private void AddQuestion()
    {
        var question = new QuestionVm(questions.Count + 1, "");
        question.AddOption("", true);
        question.AddOption();
        questions.Add(question);
    }

    private void Renumber()
    {
        for (var i = 0; i < questions.Count; i++)
            questions[i].Number = i + 1;
    }

    private void AddQuestionButton_Click(object sender, RoutedEventArgs e) => AddQuestion();

    private void RemoveQuestionButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not QuestionVm question)
            return;
        if (questions.Count == 1)
        {
            ShowError("В тесте должен остаться хотя бы один вопрос");
            return;
        }

        questions.Remove(question);
        Renumber();
    }

    private void AddOptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is QuestionVm question)
            question.AddOption();
    }

    private void RemoveOptionButton_Click(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is not OptionVm option)
            return;
        var question = option.Owner;
        if (question.Options.Count <= 2)
        {
            ShowError("У вопроса должно быть минимум два варианта");
            return;
        }

        var wasCorrect = option.IsCorrect;
        question.Options.Remove(option);
        if (wasCorrect)
            question.Options[0].IsCorrect = true;
    }

    private string? Validate()
    {
        if (TitleBox.Text.Trim().Length < 3)
            return "Название должно быть не короче трёх символов";
        foreach (var question in questions)
        {
            if (string.IsNullOrWhiteSpace(question.Text))
                return $"{question.Title}: введите текст вопроса";
            if (question.Options.Any(option => string.IsNullOrWhiteSpace(option.Text)))
                return $"{question.Title}: заполните все варианты ответа";
            if (!question.Options.Any(option => option.IsCorrect))
                return $"{question.Title}: отметьте верный вариант";
        }

        return null;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var error = Validate();
        if (error is not null)
        {
            ShowError(error);
            return;
        }

        var request = new SaveTestRequest(
            TitleBox.Text.Trim(),
            DescriptionBox.Text.Trim(),
            questions.Select(question => new QuestionEdit(
                null,
                question.Text.Trim(),
                question.Options.Select(option => option.Text.Trim()).ToList(),
                question.Options.ToList().FindIndex(option => option.IsCorrect))).ToList());

        SaveButton.IsEnabled = false;
        try
        {
            if (testId is { } id)
                await App.Api.UpdateTestAsync(id, request);
            else
                await App.Api.CreateTestAsync(request);
            DialogResult = true;
        }
        catch (ApiException ex)
        {
            ShowError(ex.Message);
            SaveButton.IsEnabled = true;
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
