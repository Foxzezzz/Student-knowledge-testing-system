using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace KnowledgeTesting.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TeacherLogin = "teacher";
    public const string TeacherPassword = "Teacher#2026";
    public const string StudentLogin = "student";
    public const string StudentPassword = "Student#2026";

    public ApiFactory()
    {
        var baseConnection = Environment.GetEnvironmentVariable("KT_TEST_DB")
            ?? "Host=localhost;Port=5432;Username=postgres;Password=pgpass123";
        var builder = new NpgsqlConnectionStringBuilder(baseConnection) { Database = "knowledge_testing_tests" };
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", builder.ConnectionString);
        Environment.SetEnvironmentVariable("Jwt__Key", "integration-tests-key-0123456789abcdef");
        Environment.SetEnvironmentVariable("Seed__Teacher__Login", TeacherLogin);
        Environment.SetEnvironmentVariable("Seed__Teacher__Password", TeacherPassword);
        Environment.SetEnvironmentVariable("Seed__Student__Login", StudentLogin);
        Environment.SetEnvironmentVariable("Seed__Student__Password", StudentPassword);

        var admin = new NpgsqlConnectionStringBuilder(baseConnection) { Database = "postgres" };
        using var connection = new NpgsqlConnection(admin.ConnectionString);
        connection.Open();
        using var command = new NpgsqlCommand("DROP DATABASE IF EXISTS knowledge_testing_tests WITH (FORCE)", connection);
        command.ExecuteNonQuery();
    }
}
