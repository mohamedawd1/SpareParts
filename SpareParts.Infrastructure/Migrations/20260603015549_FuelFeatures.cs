using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SpareParts.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FuelFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CustomerId",
                table: "FuelInvoices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SaleType",
                table: "FuelInvoices",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Cash");

            migrationBuilder.AddColumn<decimal>(
                name: "OpeningBalance",
                table: "Customers",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedAmount",
                table: "Appointments",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_FuelInvoices_CustomerId",
                table: "FuelInvoices",
                column: "CustomerId");

            migrationBuilder.AddForeignKey(
                name: "FK_FuelInvoices_Customers_CustomerId",
                table: "FuelInvoices",
                column: "CustomerId",
                principalTable: "Customers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FuelInvoices_Customers_CustomerId",
                table: "FuelInvoices");

            migrationBuilder.DropIndex(
                name: "IX_FuelInvoices_CustomerId",
                table: "FuelInvoices");

            migrationBuilder.DropColumn(
                name: "CustomerId",
                table: "FuelInvoices");

            migrationBuilder.DropColumn(
                name: "SaleType",
                table: "FuelInvoices");

            migrationBuilder.DropColumn(
                name: "OpeningBalance",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "ExpectedAmount",
                table: "Appointments");
        }
    }
}
