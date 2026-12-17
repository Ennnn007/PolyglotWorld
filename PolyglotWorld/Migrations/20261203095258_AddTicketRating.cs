using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PolyglotWorld.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketRating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "SupportTickets",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rating",
                table: "SupportTickets");
        }
    }
}
