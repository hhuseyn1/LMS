using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCreatorToSupportTicket : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupportTickets_Students_StudentId",
                table: "SupportTickets");

            migrationBuilder.RenameColumn(
                name: "StudentId",
                table: "SupportTickets",
                newName: "CreatorId");

            migrationBuilder.RenameIndex(
                name: "IX_SupportTickets_StudentId",
                table: "SupportTickets",
                newName: "IX_SupportTickets_CreatorId");

            migrationBuilder.AddColumn<string>(
                name: "CreatorName",
                table: "SupportTickets",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CreatorRole",
                table: "SupportTickets",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatorName",
                table: "SupportTickets");

            migrationBuilder.DropColumn(
                name: "CreatorRole",
                table: "SupportTickets");

            migrationBuilder.RenameColumn(
                name: "CreatorId",
                table: "SupportTickets",
                newName: "StudentId");

            migrationBuilder.RenameIndex(
                name: "IX_SupportTickets_CreatorId",
                table: "SupportTickets",
                newName: "IX_SupportTickets_StudentId");

            migrationBuilder.AddForeignKey(
                name: "FK_SupportTickets_Students_StudentId",
                table: "SupportTickets",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
