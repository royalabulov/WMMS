using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMMS.DAL.Migrations
{
    /// <inheritdoc />
    public partial class InventoryConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WareHouseInventories_WareHouseId",
                table: "WareHouseInventories");

            migrationBuilder.DropIndex(
                name: "IX_MarketInventories_MarketId",
                table: "MarketInventories");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "WareHouseInventories",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "MarketInventories",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_WareHouseInventories_WareHouseId_ProductId",
                table: "WareHouseInventories",
                columns: new[] { "WareHouseId", "ProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketInventories_MarketId_ProductId",
                table: "MarketInventories",
                columns: new[] { "MarketId", "ProductId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WareHouseInventories_WareHouseId_ProductId",
                table: "WareHouseInventories");

            migrationBuilder.DropIndex(
                name: "IX_MarketInventories_MarketId_ProductId",
                table: "MarketInventories");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "WareHouseInventories");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "MarketInventories");

            migrationBuilder.CreateIndex(
                name: "IX_WareHouseInventories_WareHouseId",
                table: "WareHouseInventories",
                column: "WareHouseId");

            migrationBuilder.CreateIndex(
                name: "IX_MarketInventories_MarketId",
                table: "MarketInventories",
                column: "MarketId");
        }
    }
}
