using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RefactorPaymentPlanStrategy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Strategy",
                table: "PaymentPlanTypes",
                newName: "TotalDurationMonths");

            migrationBuilder.AddColumn<int>(
                name: "IntervalMonths",
                table: "PaymentPlanTypes",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "BasePrice",
                table: "Faculties",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IntervalMonths",
                table: "PaymentPlanTypes");

            migrationBuilder.DropColumn(
                name: "BasePrice",
                table: "Faculties");

            migrationBuilder.RenameColumn(
                name: "TotalDurationMonths",
                table: "PaymentPlanTypes",
                newName: "Strategy");
        }
    }
}
