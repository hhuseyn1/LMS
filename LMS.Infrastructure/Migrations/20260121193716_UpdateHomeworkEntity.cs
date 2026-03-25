using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateHomeworkEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "GradedAt",
                table: "HomeworkSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "GradedByTeacherId",
                table: "HomeworkSubmissions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Modified",
                table: "HomeworkSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAt",
                table: "HomeworkSubmissions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "HomeworkSubmissions",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "HomeworkSubmissions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TeacherNote",
                table: "HomeworkSubmissions",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Comment",
                table: "Homeworks",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByTeacherId",
                table: "Homeworks",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "LessonId",
                table: "Homeworks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Modified",
                table: "Homeworks",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissions_GradedByTeacherId",
                table: "HomeworkSubmissions",
                column: "GradedByTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Homeworks_CreatedByTeacherId",
                table: "Homeworks",
                column: "CreatedByTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Homeworks_LessonId",
                table: "Homeworks",
                column: "LessonId");

            migrationBuilder.AddForeignKey(
                name: "FK_Homeworks_Lessons_LessonId",
                table: "Homeworks",
                column: "LessonId",
                principalTable: "Lessons",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks",
                column: "CreatedByTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_HomeworkSubmissions_Teachers_GradedByTeacherId",
                table: "HomeworkSubmissions",
                column: "GradedByTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Homeworks_Lessons_LessonId",
                table: "Homeworks");

            migrationBuilder.DropForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks");

            migrationBuilder.DropForeignKey(
                name: "FK_HomeworkSubmissions_Teachers_GradedByTeacherId",
                table: "HomeworkSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_HomeworkSubmissions_GradedByTeacherId",
                table: "HomeworkSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_Homeworks_CreatedByTeacherId",
                table: "Homeworks");

            migrationBuilder.DropIndex(
                name: "IX_Homeworks_LessonId",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "GradedAt",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "GradedByTeacherId",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "Modified",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "RejectedAt",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "TeacherNote",
                table: "HomeworkSubmissions");

            migrationBuilder.DropColumn(
                name: "CreatedByTeacherId",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "LessonId",
                table: "Homeworks");

            migrationBuilder.DropColumn(
                name: "Modified",
                table: "Homeworks");

            migrationBuilder.AlterColumn<string>(
                name: "Comment",
                table: "Homeworks",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
