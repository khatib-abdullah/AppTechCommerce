using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AppTechCommerce.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderStatusHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppOrderStatusHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStatus = table.Column<int>(type: "integer", nullable: true),
                    ToStatus = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppOrderStatusHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AppOrderStatusHistories_AppOrders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "AppOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppOrders_CreatorId",
                table: "AppOrders",
                column: "CreatorId");

            migrationBuilder.CreateIndex(
                name: "IX_AppOrderStatusHistories_OrderId",
                table: "AppOrderStatusHistories",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AppOrderStatusHistories");

            migrationBuilder.DropIndex(
                name: "IX_AppOrders_CreatorId",
                table: "AppOrders");
        }
    }
}
