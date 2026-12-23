using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261223160813_AddArabic : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Name_Ar",
            table: "SkillGroups",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Headline_Ar",
            table: "SiteSettings",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Lead_Ar",
            table: "SiteSettings",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Motto_Ar",
            table: "SiteSettings",
            type: "nvarchar(120)",
            maxLength: 120,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Role_Ar",
            table: "SiteSettings",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Slogan_Ar",
            table: "SiteSettings",
            type: "nvarchar(40)",
            maxLength: 40,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Name_Ar",
            table: "Projects",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Role_Ar",
            table: "Projects",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Summary_Ar",
            table: "Projects",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Label_Ar",
            table: "ProjectMetrics",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Value_Ar",
            table: "ProjectMetrics",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Text_Ar",
            table: "ProjectHighlights",
            type: "nvarchar(300)",
            maxLength: 300,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Company_Ar",
            table: "Experiences",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Description_Ar",
            table: "Experiences",
            type: "nvarchar(1000)",
            maxLength: 1000,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Place_Ar",
            table: "Experiences",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Title_Ar",
            table: "Experiences",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Name_Ar",
            table: "Educations",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");

        migrationBuilder.AddColumn<string>(
            name: "Organization_Ar",
            table: "Educations",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: false,
            defaultValue: "",
            collation: "Turkish_100_CI_AS");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Name_Ar",
            table: "SkillGroups");

        migrationBuilder.DropColumn(
            name: "Headline_Ar",
            table: "SiteSettings");

        migrationBuilder.DropColumn(
            name: "Lead_Ar",
            table: "SiteSettings");

        migrationBuilder.DropColumn(
            name: "Motto_Ar",
            table: "SiteSettings");

        migrationBuilder.DropColumn(
            name: "Role_Ar",
            table: "SiteSettings");

        migrationBuilder.DropColumn(
            name: "Slogan_Ar",
            table: "SiteSettings");

        migrationBuilder.DropColumn(
            name: "Name_Ar",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "Role_Ar",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "Summary_Ar",
            table: "Projects");

        migrationBuilder.DropColumn(
            name: "Label_Ar",
            table: "ProjectMetrics");

        migrationBuilder.DropColumn(
            name: "Value_Ar",
            table: "ProjectMetrics");

        migrationBuilder.DropColumn(
            name: "Text_Ar",
            table: "ProjectHighlights");

        migrationBuilder.DropColumn(
            name: "Company_Ar",
            table: "Experiences");

        migrationBuilder.DropColumn(
            name: "Description_Ar",
            table: "Experiences");

        migrationBuilder.DropColumn(
            name: "Place_Ar",
            table: "Experiences");

        migrationBuilder.DropColumn(
            name: "Title_Ar",
            table: "Experiences");

        migrationBuilder.DropColumn(
            name: "Name_Ar",
            table: "Educations");

        migrationBuilder.DropColumn(
            name: "Organization_Ar",
            table: "Educations");
    }
}
