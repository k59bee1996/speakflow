using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Speakflow.Data.Migrations
{
    /// <inheritdoc />
    public partial class LessonContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FrontEn",
                table: "Cards",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FrontVi",
                table: "Cards",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LessonId",
                table: "Cards",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SourceKey",
                table: "Cards",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                collation: "Latin1_General_100_BIN2");

            migrationBuilder.AddColumn<string>(
                name: "SourceType",
                table: "Cards",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Stages",
                columns: table => new
                {
                    Number = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Goal = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stages", x => x.Number);
                    table.CheckConstraint("CK_Stages_Number", "[Number] BETWEEN 1 AND 12");
                });

            migrationBuilder.CreateTable(
                name: "UserFacts",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserFacts", x => new { x.UserId, x.Key });
                    table.CheckConstraint("CK_UserFacts_Key", "LEN([Key]) > 0");
                    table.ForeignKey(
                        name: "FK_UserFacts_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    StageNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    TalkType = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    ContentJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ContentHash = table.Column<string>(type: "char(64)", nullable: false),
                    ContentVersion = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.CheckConstraint("CK_Lessons_ContentJson", "ISJSON([ContentJson]) = 1");
                    table.CheckConstraint("CK_Lessons_ContentVersion", "[ContentVersion] > 0");
                    table.CheckConstraint("CK_Lessons_Kind", "[Kind] COLLATE Latin1_General_100_BIN2 IN ('normal', 'review')");
                    table.CheckConstraint("CK_Lessons_Number", "[Number] BETWEEN 1 AND 84");
                    table.CheckConstraint("CK_Lessons_TalkType", "[TalkType] COLLATE Latin1_General_100_BIN2 IN ('fluency', 'accuracy') AND DATALENGTH([TalkType]) = 2 * LEN([TalkType])");
                    table.ForeignKey(
                        name: "FK_Lessons_Stages_StageNumber",
                        column: x => x.StageNumber,
                        principalTable: "Stages",
                        principalColumn: "Number");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cards_LessonId",
                table: "Cards",
                column: "LessonId");

            migrationBuilder.CreateIndex(
                name: "UX_Cards_UserId_SourceKey",
                table: "Cards",
                columns: new[] { "UserId", "SourceKey" },
                unique: true,
                filter: "[SourceKey] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Cards_SourceType",
                table: "Cards",
                sql: "[SourceType] IS NULL OR ([SourceType] COLLATE Latin1_General_100_BIN2 IN ('lesson', 'note', 'manual') AND DATALENGTH([SourceType]) = 2 * LEN([SourceType]))");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_StageNumber",
                table: "Lessons",
                column: "StageNumber");

            migrationBuilder.CreateIndex(
                name: "UX_Lessons_Number",
                table: "Lessons",
                column: "Number",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Cards_Lessons_LessonId",
                table: "Cards",
                column: "LessonId",
                principalTable: "Lessons",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Cards_Lessons_LessonId",
                table: "Cards");

            migrationBuilder.DropTable(
                name: "Lessons");

            migrationBuilder.DropTable(
                name: "UserFacts");

            migrationBuilder.DropTable(
                name: "Stages");

            migrationBuilder.DropIndex(
                name: "IX_Cards_LessonId",
                table: "Cards");

            migrationBuilder.DropIndex(
                name: "UX_Cards_UserId_SourceKey",
                table: "Cards");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Cards_SourceType",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "FrontEn",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "FrontVi",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "LessonId",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "SourceKey",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "SourceType",
                table: "Cards");
        }
    }
}
