using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KnowledgeTesting.Api.Data.Migrations
{
    /// <summary>
    /// Хранение копии вопросов в попытке, архивирование тестов и состояние попытки (начата или завершена).
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261212120000_AttemptSnapshots")]
    public partial class AttemptSnapshots : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_attempts_tests_TestId",
                table: "attempts");

            migrationBuilder.AddColumn<bool>(
                name: "IsArchived",
                table: "tests",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<DateTime>(
                name: "FinishedAt",
                table: "attempts",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<bool>(
                name: "IsFinished",
                table: "attempts",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "QuestionsJson",
                table: "attempts",
                type: "text",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                table: "attempts",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<string>(
                name: "TestTitle",
                table: "attempts",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            // Уже сохранённые попытки получают копию вопросов теста в его текущем состоянии.
            migrationBuilder.Sql(@"UPDATE attempts SET ""StartedAt"" = ""FinishedAt"" WHERE ""FinishedAt"" IS NOT NULL;");
            migrationBuilder.Sql(@"UPDATE attempts a SET ""TestTitle"" = t.""Title"" FROM tests t WHERE t.""Id"" = a.""TestId"";");
            migrationBuilder.Sql(@"UPDATE attempts a SET ""QuestionsJson"" = COALESCE((
    SELECT json_agg(json_build_object('id', q.""Id"", 'text', q.""Text"", 'options', q.""Options"", 'correctOptionIndex', q.""CorrectOptionIndex"") ORDER BY q.""Position"")::text
    FROM questions q WHERE q.""TestId"" = a.""TestId""), '[]');");

            migrationBuilder.AddForeignKey(
                name: "FK_attempts_tests_TestId",
                table: "attempts",
                column: "TestId",
                principalTable: "tests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_attempts_tests_TestId",
                table: "attempts");

            migrationBuilder.Sql(@"DELETE FROM attempts WHERE ""IsFinished"" = false;");
            migrationBuilder.Sql(@"UPDATE attempts SET ""FinishedAt"" = ""StartedAt"" WHERE ""FinishedAt"" IS NULL;");

            migrationBuilder.DropColumn(name: "IsArchived", table: "tests");
            migrationBuilder.DropColumn(name: "IsFinished", table: "attempts");
            migrationBuilder.DropColumn(name: "QuestionsJson", table: "attempts");
            migrationBuilder.DropColumn(name: "StartedAt", table: "attempts");
            migrationBuilder.DropColumn(name: "TestTitle", table: "attempts");

            migrationBuilder.AlterColumn<DateTime>(
                name: "FinishedAt",
                table: "attempts",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_attempts_tests_TestId",
                table: "attempts",
                column: "TestId",
                principalTable: "tests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
