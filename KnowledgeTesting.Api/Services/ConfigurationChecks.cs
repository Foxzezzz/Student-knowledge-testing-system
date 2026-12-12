namespace KnowledgeTesting.Api.Services;

/// <summary>Проверка конфигурации при запуске: небезопасные значения не допускаются в рабочем окружении.</summary>
public static class ConfigurationChecks
{
    public static readonly string[] DemoPasswords = { "Teacher#2026", "Student#2026" };

    public static IReadOnlyList<string> Validate(IConfiguration configuration, bool isDevelopment)
    {
        var errors = new List<string>();

        var connection = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connection))
            errors.Add("Не задана строка подключения ConnectionStrings__Default.");
        else if (IsPlaceholder(connection))
            errors.Add("В строке подключения остался пароль-заглушка: замените его в файле .env.");

        var key = configuration["Jwt:Key"] ?? "";
        if (key.Length < 32)
            errors.Add("Ключ Jwt__Key должен быть не короче 32 символов.");
        else if (key.Distinct().Count() < 10 || IsPlaceholder(key))
            errors.Add("Ключ Jwt__Key слишком простой или не заменён: задайте случайную строку.");

        var allowDemo = configuration.GetValue<bool>("Seed:AllowDemoCredentials");
        foreach (var section in new[] { "Seed:Teacher", "Seed:Student" })
        {
            var password = configuration[$"{section}:Password"];
            if (string.IsNullOrWhiteSpace(password))
                continue;

            var name = section.Replace(":", "_") + "_Password";
            if (password.Length < 8)
                errors.Add($"Пароль {name} короче 8 символов.");
            else if (IsPlaceholder(password))
                errors.Add($"Пароль {name} не заменён на собственное значение.");
            else if (!isDevelopment && !allowDemo && DemoPasswords.Contains(password))
                errors.Add($"Пароль {name} совпадает с демонстрационным. Задайте свой пароль либо используйте демонстрационную конфигурацию (.env.demo.example).");
        }

        return errors;
    }

    private static bool IsPlaceholder(string value) =>
        value.Contains("замените", StringComparison.OrdinalIgnoreCase)
        || value.Contains("changeme", StringComparison.OrdinalIgnoreCase)
        || value.Contains("change-me", StringComparison.OrdinalIgnoreCase);
}
