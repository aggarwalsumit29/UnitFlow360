using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261207140000_AddPurchaseRequests")]
public partial class AddPurchaseRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PurchaseRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                RequestNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                RequestDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequiredByDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                PurchaseOrderNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_PurchaseRequests", x => x.Id));

        migrationBuilder.CreateIndex("IX_PurchaseRequests_RequestNumber", "PurchaseRequests", "RequestNumber", unique: true);
        migrationBuilder.CreateIndex("IX_PurchaseRequests_Status_RequestDate", "PurchaseRequests", new[] { "Status", "RequestDate" });

        migrationBuilder.CreateTable(
            name: "PurchaseRequestLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                PurchaseRequestId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                RequestedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                Purpose = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PurchaseRequestLines", x => x.Id);
                table.ForeignKey("FK_PurchaseRequestLines_PurchaseRequests_PurchaseRequestId", x => x.PurchaseRequestId, "PurchaseRequests", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PurchaseRequestLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_PurchaseRequestLines_PurchaseRequestId", "PurchaseRequestLines", "PurchaseRequestId");
        migrationBuilder.CreateIndex("IX_PurchaseRequestLines_ItemId", "PurchaseRequestLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PurchaseRequestLines");
        migrationBuilder.DropTable("PurchaseRequests");
    }
}