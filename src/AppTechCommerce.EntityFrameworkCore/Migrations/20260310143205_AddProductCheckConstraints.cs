using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppTechCommerce.Migrations
{
    /// <inheritdoc />
    public partial class AddProductCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_AppProducts_Price_NonNegative",
                table: "AppProducts",
                sql: "\"Price\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AppProducts_StockQuantity_NonNegative",
                table: "AppProducts",
                sql: "\"StockQuantity\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_AppProducts_Price_NonNegative",
                table: "AppProducts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AppProducts_StockQuantity_NonNegative",
                table: "AppProducts");
        }
    }
}
