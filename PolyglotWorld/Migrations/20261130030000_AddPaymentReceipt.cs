using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PolyglotWorld.Data;

#nullable disable

namespace PolyglotWorld.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261130030000_AddPaymentReceipt")]
    public partial class AddPaymentReceipt : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAt",
                table: "Subscriptions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentDetail",
                table: "Subscriptions",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "Subscriptions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReceiptNo",
                table: "Subscriptions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TransactionId",
                table: "Subscriptions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "PaidAt", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "PaymentDetail", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "PaymentMethod", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "ReceiptNo", table: "Subscriptions");
            migrationBuilder.DropColumn(name: "TransactionId", table: "Subscriptions");
        }
    }
}
