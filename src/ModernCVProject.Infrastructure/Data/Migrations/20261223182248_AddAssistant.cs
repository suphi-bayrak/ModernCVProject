using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261223182248_AddAssistant : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AssistantQuestions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Text_Ar = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Text_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Text_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantQuestions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AssistantSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                AnswerLanguage = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Prompt = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Rules = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Knowledge = table.Column<string>(type: "nvarchar(max)", nullable: false),
                DailyQuestionLimit = table.Column<int>(type: "int", nullable: false),
                MonthlyTokenLimit = table.Column<int>(type: "int", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantSettings", x => x.Id);
                table.CheckConstraint("CK_AssistantSettings_Single", "[Id] = 1");
            });

        migrationBuilder.CreateTable(
            name: "AssistantUsageDays",
            columns: table => new
            {
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Questions = table.Column<int>(type: "int", nullable: false),
                Unanswered = table.Column<int>(type: "int", nullable: false),
                Failed = table.Column<int>(type: "int", nullable: false),
                InputTokens = table.Column<long>(type: "bigint", nullable: false),
                OutputTokens = table.Column<long>(type: "bigint", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AssistantUsageDays", x => x.Day);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AssistantQuestions");

        migrationBuilder.DropTable(
            name: "AssistantSettings");

        migrationBuilder.DropTable(
            name: "AssistantUsageDays");
    }
}
