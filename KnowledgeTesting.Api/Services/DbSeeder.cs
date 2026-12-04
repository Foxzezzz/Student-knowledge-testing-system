using KnowledgeTesting.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeTesting.Api.Services;

public class DbSeeder
{
    private readonly AppDbContext db;
    private readonly PasswordHasher hasher;
    private readonly IConfiguration configuration;
    private readonly ILogger<DbSeeder> logger;

    public DbSeeder(AppDbContext db, PasswordHasher hasher, IConfiguration configuration, ILogger<DbSeeder> logger)
    {
        this.db = db;
        this.hasher = hasher;
        this.configuration = configuration;
        this.logger = logger;
    }

    public async Task SeedAsync()
    {
        await SeedUserAsync("Seed:Teacher", "Преподаватель", Roles.Teacher);
        await SeedUserAsync("Seed:Student", "Студент", Roles.Student);
        if (!await db.Tests.AnyAsync())
        {
            db.Tests.AddRange(SeedTests.Create());
            await db.SaveChangesAsync();
            logger.LogInformation("Seed tests created");
        }
    }

    private async Task SeedUserAsync(string section, string defaultName, string role)
    {
        var login = configuration[$"{section}:Login"]?.Trim().ToLowerInvariant();
        var password = configuration[$"{section}:Password"];
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            return;
        if (await db.Users.AnyAsync(user => user.Login == login))
            return;

        db.Users.Add(new UserEntity
        {
            Login = login,
            FullName = configuration[$"{section}:FullName"] ?? defaultName,
            PasswordHash = hasher.Hash(password),
            Role = role
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Seed user created: role={Role}", role);
    }
}
