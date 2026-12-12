using System.Text.RegularExpressions;
using KnowledgeTesting.Api.Models;

namespace KnowledgeTesting.Api.Services;

/// <summary>Проверка входных данных после удаления лишних пробелов.</summary>
public static class InputValidation
{
    public const int MaxQuestions = 100;
    public const int MaxOptions = 10;
    public const int MaxQuestionLength = 500;
    public const int MaxOptionLength = 300;

    private static readonly Regex LoginPattern = new("^[a-z0-9._-]+$", RegexOptions.Compiled);

    public static string NormalizeLogin(string? login) => (login ?? "").Trim().ToLowerInvariant();

    public static string? ValidateLogin(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrEmpty(request.Password))
            return "Укажите логин и пароль";
        if (request.Login.Trim().Length > 50 || request.Password.Length > 100)
            return "Логин или пароль слишком длинные";
        return null;
    }

    public static string? ValidateRegistration(RegisterRequest request)
    {
        var login = NormalizeLogin(request.Login);
        if (login.Length < 3 || login.Length > 50)
            return "Логин должен содержать от 3 до 50 символов";
        if (!LoginPattern.IsMatch(login))
            return "Логин может содержать только латинские буквы, цифры и символы . _ -";

        var name = (request.FullName ?? "").Trim();
        if (name.Length < 3 || name.Length > 120)
            return "Имя должно содержать от 3 до 120 символов";

        var password = request.Password ?? "";
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 100)
            return "Пароль должен содержать от 8 до 100 символов";
        return null;
    }

    public static string? ValidateTest(SaveTestRequest request)
    {
        var title = (request.Title ?? "").Trim();
        if (title.Length < 3 || title.Length > 150)
            return "Название теста должно содержать от 3 до 150 символов";
        if ((request.Description ?? "").Trim().Length > 500)
            return "Описание теста не должно превышать 500 символов";
        if (request.Questions is null || request.Questions.Count == 0)
            return "В тесте должен быть хотя бы один вопрос";
        if (request.Questions.Count > MaxQuestions)
            return $"В тесте не может быть больше {MaxQuestions} вопросов";

        for (var i = 0; i < request.Questions.Count; i++)
        {
            var question = request.Questions[i];
            var number = i + 1;
            if (question is null)
                return $"Вопрос {number}: данные отсутствуют";

            var text = (question.Text ?? "").Trim();
            if (text.Length == 0 || text.Length > MaxQuestionLength)
                return $"Вопрос {number}: текст должен содержать от 1 до {MaxQuestionLength} символов";

            if (question.Options is null || question.Options.Count < 2)
                return $"Вопрос {number}: нужно не меньше двух вариантов ответа";
            if (question.Options.Count > MaxOptions)
                return $"Вопрос {number}: вариантов ответа не может быть больше {MaxOptions}";
            foreach (var option in question.Options)
            {
                var value = (option ?? "").Trim();
                if (value.Length == 0)
                    return $"Вопрос {number}: варианты ответа не должны быть пустыми";
                if (value.Length > MaxOptionLength)
                    return $"Вопрос {number}: вариант ответа длиннее {MaxOptionLength} символов";
            }

            if (question.CorrectOptionIndex is null)
                return $"Вопрос {number}: не указан правильный вариант";
            if (question.CorrectOptionIndex < 0 || question.CorrectOptionIndex >= question.Options.Count)
                return $"Вопрос {number}: правильный вариант выходит за границы списка";
        }

        return null;
    }
}
