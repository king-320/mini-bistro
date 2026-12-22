using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniStock.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261221122358_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Products",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Code = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Unit = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReorderLevel = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                QuantityOnHand = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                AverageCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                Version = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Products", x => x.Id);
                table.CheckConstraint("CK_Products_AverageCost_NonNegative", "CAST(\"AverageCost\" AS REAL) >= 0");
                table.CheckConstraint("CK_Products_QuantityOnHand_NonNegative", "CAST(\"QuantityOnHand\" AS REAL) >= 0");
                table.CheckConstraint("CK_Products_ReorderLevel_NonNegative", "CAST(\"ReorderLevel\" AS REAL) >= 0");
            });

        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ProductId = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                UnitCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Reason = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovements", x => x.Id);
                table.CheckConstraint("CK_StockMovements_UnitCost_NonNegative", "CAST(\"UnitCost\" AS REAL) >= 0");
                table.ForeignKey(
                    name: "FK_StockMovements_Products_ProductId",
                    column: x => x.ProductId,
                    principalTable: "Products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Products_Code",
            table: "Products",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_StockMovements_ProductId_CreatedAt_Id",
            table: "StockMovements",
            columns: new[] { "ProductId", "CreatedAt", "Id" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StockMovements");

        migrationBuilder.DropTable(
            name: "Products");
    }
}
