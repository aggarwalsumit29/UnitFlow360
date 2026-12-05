using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261205160000_AddSalesOrders")]
public partial class AddSalesOrders : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SalesOrders",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                OrderNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                PartyCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PartyNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                OrderDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                RequiredByDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                ConfirmedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesOrders", x => x.Id);
                table.ForeignKey("FK_SalesOrders_Parties_PartyId", x => x.PartyId,
                    "Parties", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SalesOrderLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                SalesOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                UnitPrice = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                DiscountPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SalesOrderLines", x => x.Id);
                table.ForeignKey("FK_SalesOrderLines_SalesOrders_SalesOrderId", x => x.SalesOrderId,
                    "SalesOrders", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_SalesOrderLines_Items_ItemId", x => x.ItemId,
                    "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_SalesOrders_OrderNumber", "SalesOrders", "OrderNumber", unique: true);
        migrationBuilder.CreateIndex("IX_SalesOrders_PartyId_OrderDate", "SalesOrders", new[] { "PartyId", "OrderDate" });
        migrationBuilder.CreateIndex("IX_SalesOrderLines_SalesOrderId", "SalesOrderLines", "SalesOrderId");
        migrationBuilder.CreateIndex("IX_SalesOrderLines_ItemId", "SalesOrderLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("SalesOrderLines");
        migrationBuilder.DropTable("SalesOrders");
    }
}