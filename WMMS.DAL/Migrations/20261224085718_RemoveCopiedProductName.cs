using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMMS.DAL.Migrations
{
    /// <inheritdoc />
    public partial class RemoveCopiedProductName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "StockTransfer");

            migrationBuilder.DropColumn(
                name: "ProductName",
                table: "MarketInventories");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "StockTransfer",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ProductName",
                table: "MarketInventories",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE t SET ProductName = p.ProductName FROM StockTransfer t JOIN Products p ON p.Id = t.ProductId;");
            migrationBuilder.Sql("UPDATE m SET ProductName = p.ProductName FROM MarketInventories m JOIN Products p ON p.Id = m.ProductId;");
        }
    }
}
