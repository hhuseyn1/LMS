using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeworkBanner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Qeyd: aşağıdakı LessonAttendances.Created sütunu mövcud model-snapshot drift-ini
            // bərpa etmək üçün avtomatik scaffold olunub. LessonAttendance entity-si BaseEntity-dən
            // miras alır, lakin əvvəlki snapshot Created sütununu daxil etmirdi.
            migrationBuilder.AddColumn<DateTime>(
                name: "Created",
                table: "LessonAttendances",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Banner",
                table: "Homeworks",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Created",
                table: "LessonAttendances");

            migrationBuilder.DropColumn(
                name: "Banner",
                table: "Homeworks");
        }
    }
}
