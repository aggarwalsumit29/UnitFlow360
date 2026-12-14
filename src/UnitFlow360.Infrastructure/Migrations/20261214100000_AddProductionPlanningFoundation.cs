using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261214100000_AddProductionPlanningFoundation")]
public partial class AddProductionPlanningFoundation : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "BillOfMaterials",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                FinishedItemId = table.Column<int>(type: "INTEGER", nullable: false),
                FinishedItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                FinishedItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                RevisionCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                EffectiveFrom = table.Column<DateTime>(type: "TEXT", nullable: false),
                EffectiveTo = table.Column<DateTime>(type: "TEXT", nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BillOfMaterials", x => x.Id);
                table.ForeignKey("FK_BillOfMaterials_Items_FinishedItemId", x => x.FinishedItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ProductionOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                OrderNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                FinishedItemId = table.Column<int>(type: "INTEGER", nullable: false),
                BillOfMaterialId = table.Column<int>(type: "INTEGER", nullable: false),
                FinishedItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                FinishedItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                BomRevisionSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                PlannedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                PlannedStartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequiredByDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                table.ForeignKey("FK_ProductionOrders_Items_FinishedItemId", x => x.FinishedItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_ProductionOrders_BillOfMaterials_BillOfMaterialId", x => x.BillOfMaterialId, "BillOfMaterials", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "BillOfMaterialLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                BillOfMaterialId = table.Column<int>(type: "INTEGER", nullable: false),
                ComponentItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ComponentItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ComponentItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                QuantityPer = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                ScrapPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BillOfMaterialLines", x => x.Id);
                table.ForeignKey("FK_BillOfMaterialLines_BillOfMaterials_BillOfMaterialId", x => x.BillOfMaterialId, "BillOfMaterials", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_BillOfMaterialLines_Items_ComponentItemId", x => x.ComponentItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_BillOfMaterials_FinishedItemId_RevisionCode", "BillOfMaterials", new[] { "FinishedItemId", "RevisionCode" }, unique: true);
        migrationBuilder.CreateIndex("IX_BillOfMaterials_FinishedItemId_Status", "BillOfMaterials", new[] { "FinishedItemId", "Status" });
        migrationBuilder.CreateIndex("IX_BillOfMaterialLines_BillOfMaterialId", "BillOfMaterialLines", "BillOfMaterialId");
        migrationBuilder.CreateIndex("IX_BillOfMaterialLines_ComponentItemId", "BillOfMaterialLines", "ComponentItemId");
        migrationBuilder.CreateIndex("IX_ProductionOrders_OrderNumber", "ProductionOrders", "OrderNumber", unique: true);
        migrationBuilder.CreateIndex("IX_ProductionOrders_FinishedItemId", "ProductionOrders", "FinishedItemId");
        migrationBuilder.CreateIndex("IX_ProductionOrders_BillOfMaterialId", "ProductionOrders", "BillOfMaterialId");
        migrationBuilder.CreateIndex("IX_ProductionOrders_Status_PlannedStartDate", "ProductionOrders", new[] { "Status", "PlannedStartDate" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "BillOfMaterialLines");
        migrationBuilder.DropTable(name: "ProductionOrders");
        migrationBuilder.DropTable(name: "BillOfMaterials");
    }
}