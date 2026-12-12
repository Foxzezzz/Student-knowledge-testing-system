using Microsoft.EntityFrameworkCore;

namespace KnowledgeTesting.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserEntity> Users => Set<UserEntity>();
    public DbSet<TestEntity> Tests => Set<TestEntity>();
    public DbSet<QuestionEntity> Questions => Set<QuestionEntity>();
    public DbSet<AttemptEntity> Attempts => Set<AttemptEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("users");
            entity.HasIndex(user => user.Login).IsUnique();
            entity.Property(user => user.Login).HasMaxLength(50);
            entity.Property(user => user.FullName).HasMaxLength(120);
            entity.Property(user => user.Role).HasMaxLength(20);
        });

        modelBuilder.Entity<TestEntity>(entity =>
        {
            entity.ToTable("tests");
            entity.Property(test => test.Title).HasMaxLength(150);
            entity.Property(test => test.Description).HasMaxLength(500);
            entity.HasMany(test => test.Questions)
                .WithOne(question => question.Test)
                .HasForeignKey(question => question.TestId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuestionEntity>(entity =>
        {
            entity.ToTable("questions");
            entity.HasIndex(question => new { question.TestId, question.Position });
        });

        modelBuilder.Entity<AttemptEntity>(entity =>
        {
            entity.ToTable("attempts");
            entity.Property(attempt => attempt.TestTitle).HasMaxLength(150);
            entity.HasOne(attempt => attempt.User)
                .WithMany(user => user.Attempts)
                .HasForeignKey(attempt => attempt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(attempt => attempt.Test)
                .WithMany()
                .HasForeignKey(attempt => attempt.TestId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(attempt => attempt.UserId);
        });
    }
}
