using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictHomeworkCreatedByTeacher : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks");

            migrationBuilder.AddForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks",
                column: "CreatedByTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks");

            migrationBuilder.AddForeignKey(
                name: "FK_Homeworks_Teachers_CreatedByTeacherId",
                table: "Homeworks",
                column: "CreatedByTeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
