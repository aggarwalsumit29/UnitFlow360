using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206150000_AddDispatchDocuments")]
public partial class AddDispatchDocuments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DispatchDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                DispatchNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                DispatchDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                PartyCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PartyNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                TransporterName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                VehicleNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                LrNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DispatchDocuments", x => x.Id);
                table.ForeignKey("FK_DispatchDocuments_Parties_PartyId", x => x.PartyId, "Parties", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_DispatchDocuments_DispatchNumber", "DispatchDocuments", "DispatchNumber", unique: true);
        migrationBuilder.CreateIndex("IX_DispatchDocuments_PartyId_DispatchDate", "DispatchDocuments", new[] { "PartyId", "DispatchDate" });
        migrationBuilder.CreateTable(
            name: "DispatchLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                DispatchDocumentId = table.Column<int>(type: "INTEGER", nullable: false),
                SalesOrderLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DispatchLines", x => x.Id);
                table.ForeignKey("FK_DispatchLines_DispatchDocuments_DispatchDocumentId", x => x.DispatchDocumentId, "DispatchDocuments", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_DispatchLines_SalesOrderLines_SalesOrderLineId", x => x.SalesOrderLineId, "SalesOrderLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_DispatchLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_DispatchLines_DispatchDocumentId", "DispatchLines", "DispatchDocumentId");
        migrationBuilder.CreateIndex("IX_DispatchLines_SalesOrderLineId", "DispatchLines", "SalesOrderLineId");
        migrationBuilder.CreateIndex("IX_DispatchLines_ItemId", "DispatchLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("DispatchLines");
        migrationBuilder.DropTable("DispatchDocuments");
    }
}