using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261211110000_AddOrderPackingWorkflow")]
public partial class AddOrderPackingWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PackingDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                PackingNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PackingDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                SalesOrderId = table.Column<int>(type: "INTEGER", nullable: false),
                PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                PartyCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PartyNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PackingDocuments", x => x.Id);
                table.ForeignKey("FK_PackingDocuments_SalesOrders_SalesOrderId", x => x.SalesOrderId, "SalesOrders", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PackingDocuments_Parties_PartyId", x => x.PartyId, "Parties", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_PackingDocuments_PackingNumber", "PackingDocuments", "PackingNumber", unique: true);
        migrationBuilder.CreateIndex("IX_PackingDocuments_SalesOrderId_PackingDate", "PackingDocuments", new[] { "SalesOrderId", "PackingDate" });
        migrationBuilder.CreateIndex("IX_PackingDocuments_PartyId", "PackingDocuments", "PartyId");
        migrationBuilder.CreateTable(
            name: "PackingLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                PackingDocumentId = table.Column<int>(type: "INTEGER", nullable: false),
                SalesOrderLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PackingLines", x => x.Id);
                table.ForeignKey("FK_PackingLines_PackingDocuments_PackingDocumentId", x => x.PackingDocumentId, "PackingDocuments", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PackingLines_SalesOrderLines_SalesOrderLineId", x => x.SalesOrderLineId, "SalesOrderLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PackingLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_PackingLines_PackingDocumentId", "PackingLines", "PackingDocumentId");
        migrationBuilder.CreateIndex("IX_PackingLines_SalesOrderLineId", "PackingLines", "SalesOrderLineId");
        migrationBuilder.CreateIndex("IX_PackingLines_ItemId", "PackingLines", "ItemId");

        migrationBuilder.AddColumn<int>(
            name: "PackingLineId",
            table: "DispatchLines",
            type: "INTEGER",
            nullable: true);
        migrationBuilder.CreateIndex("IX_DispatchLines_PackingLineId", "DispatchLines", "PackingLineId");
        migrationBuilder.AddForeignKey(
            name: "FK_DispatchLines_PackingLines_PackingLineId",
            table: "DispatchLines",
            column: "PackingLineId",
            principalTable: "PackingLines",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_DispatchLines_PackingLines_PackingLineId", "DispatchLines");
        migrationBuilder.DropIndex("IX_DispatchLines_PackingLineId", "DispatchLines");
        migrationBuilder.DropColumn("PackingLineId", "DispatchLines");
        migrationBuilder.DropTable("PackingLines");
        migrationBuilder.DropTable("PackingDocuments");
    }
}
