using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206170000_AddProcurementDocuments")]
public partial class AddProcurementDocuments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PurchaseOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                OrderNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                OrderDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                ExpectedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                SupplierId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                SupplierNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                SupplierReference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseOrders", x => x.Id);
                table.ForeignKey("FK_PurchaseOrders_Suppliers_SupplierId", x => x.SupplierId, "Suppliers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_PurchaseOrders_OrderNumber", "PurchaseOrders", "OrderNumber", unique: true);
        migrationBuilder.CreateIndex("IX_PurchaseOrders_SupplierId_OrderDate", "PurchaseOrders", new[] { "SupplierId", "OrderDate" });

        migrationBuilder.CreateTable(
            name: "PurchaseOrderLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                PurchaseOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                OrderedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                UnitCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseOrderLines", x => x.Id);
                table.ForeignKey("FK_PurchaseOrderLines_PurchaseOrders_PurchaseOrderId", x => x.PurchaseOrderId, "PurchaseOrders", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PurchaseOrderLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_PurchaseOrderLines_PurchaseOrderId", "PurchaseOrderLines", "PurchaseOrderId");
        migrationBuilder.CreateIndex("IX_PurchaseOrderLines_ItemId", "PurchaseOrderLines", "ItemId");

        migrationBuilder.CreateTable(
            name: "GoodsReceipts",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                ReceiptNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReceiptDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                PurchaseOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                PurchaseOrderNumberSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                SupplierId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                SupplierChallanNumber = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceipts", x => x.Id);
                table.ForeignKey("FK_GoodsReceipts_PurchaseOrders_PurchaseOrderId", x => x.PurchaseOrderId, "PurchaseOrders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_GoodsReceipts_Suppliers_SupplierId", x => x.SupplierId, "Suppliers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_GoodsReceipts_ReceiptNumber", "GoodsReceipts", "ReceiptNumber", unique: true);
        migrationBuilder.CreateIndex("IX_GoodsReceipts_PurchaseOrderId", "GoodsReceipts", "PurchaseOrderId");
        migrationBuilder.CreateIndex("IX_GoodsReceipts_SupplierId", "GoodsReceipts", "SupplierId");

        migrationBuilder.CreateTable(
            name: "GoodsReceiptLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                GoodsReceiptId = table.Column<int>(type: "INTEGER", nullable: false),
                PurchaseOrderLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                AcceptedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                RejectedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                RejectionReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_GoodsReceiptLines", x => x.Id);
                table.ForeignKey("FK_GoodsReceiptLines_GoodsReceipts_GoodsReceiptId", x => x.GoodsReceiptId, "GoodsReceipts", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_GoodsReceiptLines_PurchaseOrderLines_PurchaseOrderLineId", x => x.PurchaseOrderLineId, "PurchaseOrderLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_GoodsReceiptLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_GoodsReceiptLines_GoodsReceiptId", "GoodsReceiptLines", "GoodsReceiptId");
        migrationBuilder.CreateIndex("IX_GoodsReceiptLines_PurchaseOrderLineId", "GoodsReceiptLines", "PurchaseOrderLineId");
        migrationBuilder.CreateIndex("IX_GoodsReceiptLines_ItemId", "GoodsReceiptLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("GoodsReceiptLines");
        migrationBuilder.DropTable("GoodsReceipts");
        migrationBuilder.DropTable("PurchaseOrderLines");
        migrationBuilder.DropTable("PurchaseOrders");
    }
}
