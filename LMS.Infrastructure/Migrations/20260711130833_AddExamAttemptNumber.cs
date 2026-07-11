using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddExamAttemptNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId",
                table: "ExamSubmissions");

            // Existing submissions become attempt 1 (data backfill). New inserts always set the
            // attempt number explicitly in code, so the column default is not relied upon.
            migrationBuilder.AddColumn<int>(
                name: "AttemptNumber",
                table: "ExamSubmissions",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId_AttemptNumber",
                table: "ExamSubmissions",
                columns: new[] { "ExamId", "StudentId", "AttemptNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId_AttemptNumber",
                table: "ExamSubmissions");

            migrationBuilder.DropColumn(
                name: "AttemptNumber",
                table: "ExamSubmissions");

            migrationBuilder.CreateIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId",
                table: "ExamSubmissions",
                columns: new[] { "ExamId", "StudentId" },
                unique: true);
        }
    }
}
