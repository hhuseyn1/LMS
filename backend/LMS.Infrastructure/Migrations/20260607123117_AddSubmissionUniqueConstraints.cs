using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSubmissionUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_HomeworkSubmissions_HomeworkId_StudentId",
                table: "HomeworkSubmissions",
                columns: new[] { "HomeworkId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId",
                table: "ExamSubmissions",
                columns: new[] { "ExamId", "StudentId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_HomeworkSubmissions_HomeworkId_StudentId",
                table: "HomeworkSubmissions");

            migrationBuilder.DropIndex(
                name: "UX_ExamSubmissions_ExamId_StudentId",
                table: "ExamSubmissions");
        }
    }
}
