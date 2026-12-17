using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PolyglotWorld.Data;

#nullable disable

namespace PolyglotWorld.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130010000_AddUserMute")]
    public partial class AddUserMute : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BadWordStrikes",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "MutedUntil",
                table: "Users",
                type: "datetime2",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BadWordStrikes",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "MutedUntil",
                table: "Users");
        }
    }
}
