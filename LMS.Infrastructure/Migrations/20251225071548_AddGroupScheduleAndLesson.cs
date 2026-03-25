using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupScheduleAndLesson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GroupScheduleRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    DayOfWeek = table.Column<int>(type: "integer", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    MainTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GroupScheduleRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GroupScheduleRules_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GroupScheduleRules_Teachers_MainTeacherId",
                        column: x => x.MainTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Lessons",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    GroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "interval", nullable: false),
                    Duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    MainTeacherId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubstituteTeacherId = table.Column<Guid>(type: "uuid", nullable: true),
                    ScheduleRuleId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsCancelled = table.Column<bool>(type: "boolean", nullable: false),
                    Note = table.Column<string>(type: "text", nullable: true),
                    Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lessons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lessons_GroupScheduleRules_ScheduleRuleId",
                        column: x => x.ScheduleRuleId,
                        principalTable: "GroupScheduleRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Lessons_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lessons_Teachers_MainTeacherId",
                        column: x => x.MainTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lessons_Teachers_SubstituteTeacherId",
                        column: x => x.SubstituteTeacherId,
                        principalTable: "Teachers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GroupScheduleRules_GroupId_DayOfWeek",
                table: "GroupScheduleRules",
                columns: new[] { "GroupId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_GroupScheduleRules_MainTeacherId_DayOfWeek",
                table: "GroupScheduleRules",
                columns: new[] { "MainTeacherId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_GroupScheduleRules_RoomId_DayOfWeek",
                table: "GroupScheduleRules",
                columns: new[] { "RoomId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_GroupScheduleRules_ValidFrom_ValidTo",
                table: "GroupScheduleRules",
                columns: new[] { "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_GroupId",
                table: "Lessons",
                columns: new[] { "Date", "GroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_MainTeacherId",
                table: "Lessons",
                columns: new[] { "Date", "MainTeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_RoomId",
                table: "Lessons",
                columns: new[] { "Date", "RoomId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_Date_SubstituteTeacherId",
                table: "Lessons",
                columns: new[] { "Date", "SubstituteTeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_GroupId",
                table: "Lessons",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_MainTeacherId",
                table: "Lessons",
                column: "MainTeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_ScheduleRuleId",
                table: "Lessons",
                column: "ScheduleRuleId");

            migrationBuilder.CreateIndex(
                name: "IX_Lessons_SubstituteTeacherId",
                table: "Lessons",
                column: "SubstituteTeacherId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Lessons");

            migrationBuilder.DropTable(
                name: "GroupScheduleRules");
        }
    }
}
