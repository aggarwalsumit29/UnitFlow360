using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261208130000_AddSupplierMaterialReturns")]
public partial class AddSupplierMaterialReturns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupplierMaterialReturns",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                ReturnNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReturnDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                SupplierId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                SupplierNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                ReplacementStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                ReplacementPurchaseOrderNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                SupplierReference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierMaterialReturns", x => x.Id);
                table.ForeignKey("FK_SupplierMaterialReturns_Suppliers_SupplierId", x => x.SupplierId, "Suppliers", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateTable(
            name: "SupplierMaterialReturnLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                SupplierMaterialReturnId = table.Column<int>(type: "INTEGER", nullable: false),
                GoodsReceiptLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                Reason = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierMaterialReturnLines", x => x.Id);
                table.ForeignKey("FK_SupplierMaterialReturnLines_SupplierMaterialReturns_SupplierMaterialReturnId", x => x.SupplierMaterialReturnId, "SupplierMaterialReturns", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_SupplierMaterialReturnLines_GoodsReceiptLines_GoodsReceiptLineId", x => x.GoodsReceiptLineId, "GoodsReceiptLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupplierMaterialReturnLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_SupplierMaterialReturns_ReturnNumber", "SupplierMaterialReturns", "ReturnNumber", unique: true);
        migrationBuilder.CreateIndex("IX_SupplierMaterialReturns_SupplierId", "SupplierMaterialReturns", "SupplierId");
        migrationBuilder.CreateIndex("IX_SupplierMaterialReturnLines_GoodsReceiptLineId", "SupplierMaterialReturnLines", "GoodsReceiptLineId");
        migrationBuilder.CreateIndex("IX_SupplierMaterialReturnLines_ItemId", "SupplierMaterialReturnLines", "ItemId");
        migrationBuilder.CreateIndex("IX_SupplierMaterialReturnLines_SupplierMaterialReturnId", "SupplierMaterialReturnLines", "SupplierMaterialReturnId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SupplierMaterialReturnLines");
        migrationBuilder.DropTable(name: "SupplierMaterialReturns");
    }
}