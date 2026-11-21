using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceStripeWithManualPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StripeSessionId",
                table: "PaymentInstallments");

            migrationBuilder.AddColumn<Guid>(
                name: "PaidById",
                table: "PaymentInstallments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentNote",
                table: "PaymentInstallments",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaidById",
                table: "PaymentInstallments");

            migrationBuilder.DropColumn(
                name: "PaymentNote",
                table: "PaymentInstallments");

            migrationBuilder.AddColumn<string>(
                name: "StripeSessionId",
                table: "PaymentInstallments",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);
        }
    }
}
