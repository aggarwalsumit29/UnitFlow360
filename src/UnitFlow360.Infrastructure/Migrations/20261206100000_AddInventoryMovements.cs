using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206100000_AddInventoryMovements")]
public partial class AddInventoryMovements : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StockMovements",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                DocumentNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                MovementType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                MovementDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_StockMovements", x => x.Id));

        migrationBuilder.CreateTable(
            name: "StockMovementLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                StockMovementId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StockMovementLines", x => x.Id);
                table.ForeignKey("FK_StockMovementLines_StockMovements_StockMovementId", x => x.StockMovementId,
                    "StockMovements", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_StockMovementLines_Items_ItemId", x => x.ItemId,
                    "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_StockMovements_DocumentNumber", "StockMovements", "DocumentNumber", unique: true);
        migrationBuilder.CreateIndex("IX_StockMovements_MovementDate", "StockMovements", "MovementDate");
        migrationBuilder.CreateIndex("IX_StockMovementLines_StockMovementId", "StockMovementLines", "StockMovementId");
        migrationBuilder.CreateIndex("IX_StockMovementLines_ItemId", "StockMovementLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("StockMovementLines");
        migrationBuilder.DropTable("StockMovements");
    }
}
