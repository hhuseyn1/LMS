using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceSubstituteTeacherIdWithName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SubstituteTeacherName",
                table: "Lessons",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Lessons" AS l
                SET "SubstituteTeacherName" = LEFT(TRIM(CONCAT_WS(' ', t."Name", t."Surname")), 200)
                FROM "Teachers" AS t
                WHERE l."SubstituteTeacherId" IS NOT NULL
                  AND l."SubstituteTeacherId" = t."Id";
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Lessons_Teachers_SubstituteTeacherId",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_Date_SubstituteTeacherId",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_SubstituteTeacherId",
                table: "Lessons");

            migrationBuilder.DropColumn(
                name: "SubstituteTeacherId",
                table: "Lessons");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SubstituteTeacherName",
                table: "Lessons");

            migrationBuilder.AddColumn<Guid>(
                name: "SubstituteTeacherId",
                table: "Lessons",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_SubstituteTeacherId",
                table: "Lessons",
                columns: new[] { "Date", "SubstituteTeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SubstituteTeacherId",
                table: "Lessons",
                column: "SubstituteTeacherId");

            migrationBuilder.AddForeignKey(
                name: "FK_Lessons_Teachers_SubstituteTeacherId",
                table: "Lessons",
                column: "SubstituteTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
