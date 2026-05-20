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
            // Note: the LessonAttendances.Created column below was automatically scaffolded to fix
            // an existing model-snapshot drift. LessonAttendance inherits from BaseEntity,
            // but the previous snapshot did not include the Created column.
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
