using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Lessons_Date_GroupId",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_HomeworkSubmissions_HomeworkId",
                table: "HomeworkSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_ExamSubmissions_ExamId",
                table: "ExamSubmissions");

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_Created",
                table: "Teachers",
                column: "Created");

            migrationBuilder.CreateIndex(
                name: "IX_Students_Created",
                table: "Students",
                column: "Created");

            migrationBuilder.CreateIndex(
                name: "IX_Students_GraduatedAt",
                table: "Students",
                column: "GraduatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Students_GroupId_Active",
                table: "Students",
                columns: new[] { "GroupId", "GraduatedAt" },
                filter: "\"GraduatedAt\" IS NULL AND \"Disabled\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentInstallments_DueDate_Unpaid",
                table: "PaymentInstallments",
                columns: new[] { "DueDate", "PaidAt" },
                filter: "\"PaidAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentInstallments_OverdueReminderSentAt",
                table: "PaymentInstallments",
                column: "OverdueReminderSentAt");

            migrationBuilder.CreateIndex(
                name: "IX_Managers_Created",
                table: "Managers",
                column: "Created");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_GroupId_IsCancelled",
                table: "Lessons",
                columns: new[] { "Date", "GroupId", "IsCancelled" });

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissions_HomeworkId_Status",
                table: "HomeworkSubmissions",
                columns: new[] { "HomeworkId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Groups_Created",
                table: "Groups",
                column: "Created");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSubmissions_ExamId_Grade",
                table: "ExamSubmissions",
                columns: new[] { "ExamId", "Grade" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teachers_Created",
                table: "Teachers");

            migrationBuilder.DropIndex(
                name: "IX_Students_Created",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_GraduatedAt",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_GroupId_Active",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_PaymentInstallments_DueDate_Unpaid",
                table: "PaymentInstallments");

            migrationBuilder.DropIndex(
                name: "IX_PaymentInstallments_OverdueReminderSentAt",
                table: "PaymentInstallments");

            migrationBuilder.DropIndex(
                name: "IX_Managers_Created",
                table: "Managers");

            migrationBuilder.DropIndex(
                name: "IX_Lessons_Date_GroupId_IsCancelled",
                table: "Lessons");

            migrationBuilder.DropIndex(
                name: "IX_HomeworkSubmissions_HomeworkId_Status",
                table: "HomeworkSubmissions");

            migrationBuilder.DropIndex(
                name: "IX_Groups_Created",
                table: "Groups");

            migrationBuilder.DropIndex(
                name: "IX_ExamSubmissions_ExamId_Grade",
                table: "ExamSubmissions");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_GroupId",
                table: "Lessons",
                columns: new[] { "Date", "GroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_HomeworkSubmissions_HomeworkId",
                table: "HomeworkSubmissions",
                column: "HomeworkId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSubmissions_ExamId",
                table: "ExamSubmissions",
                column: "ExamId");
        }
    }
}
