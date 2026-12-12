using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Xunit;

namespace KnowledgeTesting.Tests;

/// <summary>
/// Запускает API на отдельной временной базе PostgreSQL с уникальным названием.
/// Фабрика удаляет только ту базу, которую создала сама, поэтому рабочие данные не затрагиваются.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TeacherLogin = "teacher";
    public const string TeacherPassword = "Teacher#2026";
    public const string StudentLogin = "student";
    public const string StudentPassword = "Student#2026";
    public const string JwtKey = "integration-tests-key-0123456789abcdef";
    private const string DatabasePrefix = "knowledge_testing_tests_";

    private readonly string adminConnection;
    private readonly bool ownsDatabase;

    public ApiFactory() : this(null, 100_000)
    {
    }

    private ApiFactory(string? existingDatabase, int authPermitPerMinute)
    {
        var baseConnection = Environment.GetEnvironmentVariable("KT_TEST_DB")
            ?? "Host=localhost;Port=5432;Username=postgres;Password=postgres";
        ownsDatabase = existingDatabase is null;
        DatabaseName = existingDatabase ?? DatabasePrefix + Guid.NewGuid().ToString("N")[..12];
        adminConnection = new NpgsqlConnectionStringBuilder(baseConnection) { Database = "postgres" }.ConnectionString;

        var connection = new NpgsqlConnectionStringBuilder(baseConnection) { Database = DatabaseName };
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", connection.ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Key", JwtKey);
        Environment.SetEnvironmentVariable("Seed__Teacher__Login", TeacherLogin);
        Environment.SetEnvironmentVariable("Seed__Teacher__Password", TeacherPassword);
        Environment.SetEnvironmentVariable("Seed__Student__Login", StudentLogin);
        Environment.SetEnvironmentVariable("Seed__Student__Password", StudentPassword);
        Environment.SetEnvironmentVariable("RateLimit__AuthPermitPerMinute", authPermitPerMinute.ToString());
        Environment.SetEnvironmentVariable("RateLimit__GeneralPermitPerMinute", "1000000");

        // Приложение читает настройки при создании узла, поэтому создаём его сразу, пока переменные окружения актуальны.
        _ = Server;
    }

    public string DatabaseName { get; }

    /// <summary>Фабрика с жёстким ограничением частоты запросов авторизации.</summary>
    public static ApiFactory WithAuthLimit(int permitPerMinute) => new(null, permitPerMinute);

    /// <summary>Второй экземпляр приложения на той же базе: имитирует повторный запуск сервера.</summary>
    public static ApiFactory AttachTo(ApiFactory other) => new(other.DatabaseName, 100_000);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && ownsDatabase && DatabaseName.StartsWith(DatabasePrefix, StringComparison.Ordinal))
        {
            NpgsqlConnection.ClearAllPools();
            using var connection = new NpgsqlConnection(adminConnection);
            connection.Open();
            using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{DatabaseName}\" WITH (FORCE)", connection);
            command.ExecuteNonQuery();
        }
    }
}

[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
}
