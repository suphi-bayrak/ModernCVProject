using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ModernCVProject.Infrastructure.Data.Migrations;

/// <inheritdoc />
public partial class _20261223052436_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AspNetRoles",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                LastLoginAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                AccessFailedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "DataProtectionKeys",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                FriendlyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Xml = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Educations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Year = table.Column<int>(type: "int", nullable: true),
                Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Name_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Name_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Organization_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Organization_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Educations", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Experiences",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Company_En = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Company_Tr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Description_En = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false, collation: "Turkish_100_CI_AS"),
                Description_Tr = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false, collation: "Turkish_100_CI_AS"),
                Place_En = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Place_Tr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Title_En = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Title_Tr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Experiences", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Messages",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false, collation: "Turkish_100_CI_AS"),
                Subject = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false, collation: "Turkish_100_CI_AS"),
                Language = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Messages", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Projects",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                IsFeatured = table.Column<bool>(type: "bit", nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Name_En = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Name_Tr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false, collation: "Turkish_100_CI_AS"),
                Role_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Role_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Summary_En = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false, collation: "Turkish_100_CI_AS"),
                Summary_Tr = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false, collation: "Turkish_100_CI_AS"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projects", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SiteSettings",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                Phone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                LinkedInUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                GitHubUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ShowPhone = table.Column<bool>(type: "bit", nullable: false),
                ShowOpenToWork = table.Column<bool>(type: "bit", nullable: false),
                ShowScene = table.Column<bool>(type: "bit", nullable: false),
                ShowContactForm = table.Column<bool>(type: "bit", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                Headline_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Headline_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Lead_En = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false, collation: "Turkish_100_CI_AS"),
                Lead_Tr = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false, collation: "Turkish_100_CI_AS"),
                Motto_En = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false, collation: "Turkish_100_CI_AS"),
                Motto_Tr = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false, collation: "Turkish_100_CI_AS"),
                Role_En = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Role_Tr = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Turkish_100_CI_AS"),
                Slogan_En = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false, collation: "Turkish_100_CI_AS"),
                Slogan_Tr = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false, collation: "Turkish_100_CI_AS")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SiteSettings", x => x.Id);
                table.CheckConstraint("CK_SiteSettings_Single", "[Id] = 1");
            });

        migrationBuilder.CreateTable(
            name: "SkillGroups",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Level = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Name_En = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                Name_Tr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                DeletedAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SkillGroups", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "VisitDays",
            columns: table => new
            {
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Count = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VisitDays", x => x.Day);
            });

        migrationBuilder.CreateTable(
            name: "AspNetRoleClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RoleId = table.Column<int>(type: "int", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ActivityLogs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                At = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                UserId = table.Column<int>(type: "int", nullable: true),
                Text = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityLogs", x => x.Id);
                table.ForeignKey(
                    name: "FK_ActivityLogs_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserRoles",
            columns: table => new
            {
                UserId = table.Column<int>(type: "int", nullable: false),
                RoleId = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "AspNetRoles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            columns: table => new
            {
                UserId = table.Column<int>(type: "int", nullable: false),
                LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MessageReplies",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MessageId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<int>(type: "int", nullable: true),
                Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false),
                IsEmailed = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MessageReplies", x => x.Id);
                table.ForeignKey(
                    name: "FK_MessageReplies_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_MessageReplies_Messages_MessageId",
                    column: x => x.MessageId,
                    principalTable: "Messages",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProjectHighlights",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ProjectId = table.Column<int>(type: "int", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Text_En = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false, collation: "Turkish_100_CI_AS"),
                Text_Tr = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false, collation: "Turkish_100_CI_AS")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProjectHighlights", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProjectHighlights_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProjectMetrics",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ProjectId = table.Column<int>(type: "int", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Label_En = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                Label_Tr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                Value_En = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS"),
                Value_Tr = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Turkish_100_CI_AS")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProjectMetrics", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProjectMetrics_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProjectTechnologies",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ProjectId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false, collation: "Turkish_100_CI_AS"),
                SortOrder = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProjectTechnologies", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProjectTechnologies_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Skills",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SkillGroupId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false, collation: "Turkish_100_CI_AS"),
                SortOrder = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Skills", x => x.Id);
                table.ForeignKey(
                    name: "FK_Skills_SkillGroups_SkillGroupId",
                    column: x => x.SkillGroupId,
                    principalTable: "SkillGroups",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityLogs_At",
            table: "ActivityLogs",
            column: "At");

        migrationBuilder.CreateIndex(
            name: "IX_ActivityLogs_UserId",
            table: "ActivityLogs",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetRoleClaims_RoleId",
            table: "AspNetRoleClaims",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "RoleNameIndex",
            table: "AspNetRoles",
            column: "NormalizedName",
            unique: true,
            filter: "[NormalizedName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserRoles_RoleId",
            table: "AspNetUserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            table: "AspNetUsers",
            column: "NormalizedEmail");

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true,
            filter: "[NormalizedUserName] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_Educations_DeletedAt",
            table: "Educations",
            column: "DeletedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Educations_Status_Type",
            table: "Educations",
            columns: new[] { "Status", "Type" });

        migrationBuilder.CreateIndex(
            name: "IX_Experiences_DeletedAt",
            table: "Experiences",
            column: "DeletedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Experiences_Status_StartDate",
            table: "Experiences",
            columns: new[] { "Status", "StartDate" });

        migrationBuilder.CreateIndex(
            name: "IX_MessageReplies_MessageId",
            table: "MessageReplies",
            column: "MessageId");

        migrationBuilder.CreateIndex(
            name: "IX_MessageReplies_UserId",
            table: "MessageReplies",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_DeletedAt",
            table: "Messages",
            column: "DeletedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Messages_Status_CreatedAt",
            table: "Messages",
            columns: new[] { "Status", "CreatedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ProjectHighlights_ProjectId",
            table: "ProjectHighlights",
            column: "ProjectId");

        migrationBuilder.CreateIndex(
            name: "IX_ProjectMetrics_ProjectId",
            table: "ProjectMetrics",
            column: "ProjectId");

        migrationBuilder.CreateIndex(
            name: "IX_Projects_DeletedAt",
            table: "Projects",
            column: "DeletedAt");

        migrationBuilder.CreateIndex(
            name: "IX_Projects_Status_SortOrder",
            table: "Projects",
            columns: new[] { "Status", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_ProjectTechnologies_ProjectId",
            table: "ProjectTechnologies",
            column: "ProjectId");

        migrationBuilder.CreateIndex(
            name: "IX_SkillGroups_DeletedAt",
            table: "SkillGroups",
            column: "DeletedAt");

        migrationBuilder.CreateIndex(
            name: "IX_SkillGroups_SortOrder",
            table: "SkillGroups",
            column: "SortOrder");

        migrationBuilder.CreateIndex(
            name: "IX_Skills_SkillGroupId",
            table: "Skills",
            column: "SkillGroupId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ActivityLogs");

        migrationBuilder.DropTable(
            name: "AspNetRoleClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins");

        migrationBuilder.DropTable(
            name: "AspNetUserRoles");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens");

        migrationBuilder.DropTable(
            name: "DataProtectionKeys");

        migrationBuilder.DropTable(
            name: "Educations");

        migrationBuilder.DropTable(
            name: "Experiences");

        migrationBuilder.DropTable(
            name: "MessageReplies");

        migrationBuilder.DropTable(
            name: "ProjectHighlights");

        migrationBuilder.DropTable(
            name: "ProjectMetrics");

        migrationBuilder.DropTable(
            name: "ProjectTechnologies");

        migrationBuilder.DropTable(
            name: "SiteSettings");

        migrationBuilder.DropTable(
            name: "Skills");

        migrationBuilder.DropTable(
            name: "VisitDays");

        migrationBuilder.DropTable(
            name: "AspNetRoles");

        migrationBuilder.DropTable(
            name: "AspNetUsers");

        migrationBuilder.DropTable(
            name: "Messages");

        migrationBuilder.DropTable(
            name: "Projects");

        migrationBuilder.DropTable(
            name: "SkillGroups");
    }
}
