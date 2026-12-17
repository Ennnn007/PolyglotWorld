using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PolyglotWorld.Data;

#nullable disable

namespace PolyglotWorld.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130020000_AddQuestionSpokenText")]
    public partial class AddQuestionSpokenText : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SpokenText",
                table: "Questions",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SpokenText",
                table: "Questions");
        }
    }
}
