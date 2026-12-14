using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261214110000_AddProductionExecutionDocuments")]
public partial class AddProductionExecutionDocuments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ProductionExecutionDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                DocumentNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                DocumentType = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ProductionOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                StockMovementId = table.Column<int>(type: "INTEGER", nullable: false),
                DocumentDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionExecutionDocuments", x => x.Id);
                table.ForeignKey("FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrderId", x => x.ProductionOrderId, "ProductionOrders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ProductionExecutionDocuments_StockMovements_StockMovementId", x => x.StockMovementId, "StockMovements", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductionExecutionLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                ProductionExecutionDocumentId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionExecutionLines", x => x.Id);
                table.ForeignKey("FK_ProductionExecutionLines_ProductionExecutionDocuments_ProductionExecutionDocumentId", x => x.ProductionExecutionDocumentId, "ProductionExecutionDocuments", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_ProductionExecutionLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_ProductionExecutionDocuments_DocumentNumber", "ProductionExecutionDocuments", "DocumentNumber", unique: true);
        migrationBuilder.CreateIndex("IX_ProductionExecutionDocuments_ProductionOrderId_DocumentDate", "ProductionExecutionDocuments", new[] { "ProductionOrderId", "DocumentDate" });
        migrationBuilder.CreateIndex("IX_ProductionExecutionDocuments_StockMovementId", "ProductionExecutionDocuments", "StockMovementId", unique: true);
        migrationBuilder.CreateIndex("IX_ProductionExecutionLines_ProductionExecutionDocumentId", "ProductionExecutionLines", "ProductionExecutionDocumentId");
        migrationBuilder.CreateIndex("IX_ProductionExecutionLines_ItemId", "ProductionExecutionLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ProductionExecutionLines");
        migrationBuilder.DropTable(name: "ProductionExecutionDocuments");
    }
}