using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261213100000_AddSupplierReturns")]
public partial class AddSupplierReturns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupplierReturns",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                ReturnNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReturnDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                SupplierId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                GoodsReceiptId = table.Column<int>(type: "INTEGER", nullable: false),
                GoodsReceiptNumberSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReturnType = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierReturns", x => x.Id);
                table.ForeignKey("FK_SupplierReturns_Suppliers_SupplierId", x => x.SupplierId, "Suppliers", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupplierReturns_GoodsReceipts_GoodsReceiptId", x => x.GoodsReceiptId, "GoodsReceipts", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupplierReturnLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                SupplierReturnId = table.Column<int>(type: "INTEGER", nullable: false),
                GoodsReceiptLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                ReplacementReceivedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                Reason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierReturnLines", x => x.Id);
                table.ForeignKey("FK_SupplierReturnLines_SupplierReturns_SupplierReturnId", x => x.SupplierReturnId, "SupplierReturns", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_SupplierReturnLines_GoodsReceiptLines_GoodsReceiptLineId", x => x.GoodsReceiptLineId, "GoodsReceiptLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupplierReturnLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_SupplierReturns_ReturnNumber", "SupplierReturns", "ReturnNumber", unique: true);
        migrationBuilder.CreateIndex("IX_SupplierReturns_SupplierId_ReturnDate", "SupplierReturns", new[] { "SupplierId", "ReturnDate" });
        migrationBuilder.CreateIndex("IX_SupplierReturns_GoodsReceiptId", "SupplierReturns", "GoodsReceiptId");
        migrationBuilder.CreateIndex("IX_SupplierReturnLines_SupplierReturnId", "SupplierReturnLines", "SupplierReturnId");
        migrationBuilder.CreateIndex("IX_SupplierReturnLines_GoodsReceiptLineId", "SupplierReturnLines", "GoodsReceiptLineId");
        migrationBuilder.CreateIndex("IX_SupplierReturnLines_ItemId", "SupplierReturnLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SupplierReturnLines");
        migrationBuilder.DropTable(name: "SupplierReturns");
    }
}
