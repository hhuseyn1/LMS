using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentReminderLogAndFreezeRework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentInstallments_OverdueReminderSentAt",
                table: "PaymentInstallments");

            migrationBuilder.DropColumn(
                name: "OverdueReminderSentAt",
                table: "PaymentInstallments");

            migrationBuilder.DropColumn(
                name: "ReminderSentDay",
                table: "PaymentInstallments");

            migrationBuilder.DropColumn(
                name: "ReminderSentWeek",
                table: "PaymentInstallments");

            migrationBuilder.CreateTable(
                name: "PaymentReminderLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PaymentInstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReminderType = table.Column<int>(type: "integer", nullable: false),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentReminderLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentReminderLogs_PaymentInstallments_PaymentInstallmentId",
                        column: x => x.PaymentInstallmentId,
                        principalTable: "PaymentInstallments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentReminderLogs_Installment_Type",
                table: "PaymentReminderLogs",
                columns: new[] { "PaymentInstallmentId", "ReminderType" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentReminderLogs");

            migrationBuilder.AddColumn<DateTime>(
                name: "OverdueReminderSentAt",
                table: "PaymentInstallments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ReminderSentDay",
                table: "PaymentInstallments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ReminderSentWeek",
                table: "PaymentInstallments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentInstallments_OverdueReminderSentAt",
                table: "PaymentInstallments",
                column: "OverdueReminderSentAt");
        }
    }
}
