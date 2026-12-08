using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261208100000_AddSupplierQuotationsAndPartyReturns")]
public partial class AddSupplierQuotationsAndPartyReturns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SupplierQuotations",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                QuotationNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PurchaseRequestId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierId = table.Column<int>(type: "INTEGER", nullable: false),
                SupplierCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                SupplierNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                QuotationDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                ValidUntil = table.Column<DateTime>(type: "TEXT", nullable: true),
                DeliveryLeadTimeDays = table.Column<int>(type: "INTEGER", nullable: true),
                FreightCharges = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                OtherCharges = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                PaymentTerms = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierQuotations", x => x.Id);
                table.ForeignKey("FK_SupplierQuotations_PurchaseRequests_PurchaseRequestId", x => x.PurchaseRequestId, "PurchaseRequests", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupplierQuotations_Suppliers_SupplierId", x => x.SupplierId, "Suppliers", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PartyMaterialReturns",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                ReturnNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ReturnDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                PartyId = table.Column<int>(type: "INTEGER", nullable: false),
                PartyCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PartyNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Reference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PartyMaterialReturns", x => x.Id);
                table.ForeignKey("FK_PartyMaterialReturns_Parties_PartyId", x => x.PartyId, "Parties", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SupplierQuotationLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                SupplierQuotationId = table.Column<int>(type: "INTEGER", nullable: false),
                PurchaseRequestLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                QuotedQuantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false),
                UnitRate = table.Column<decimal>(type: "TEXT", precision: 18, scale: 2, nullable: false),
                TaxPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SupplierQuotationLines", x => x.Id);
                table.ForeignKey("FK_SupplierQuotationLines_SupplierQuotations_SupplierQuotationId", x => x.SupplierQuotationId, "SupplierQuotations", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_SupplierQuotationLines_PurchaseRequestLines_PurchaseRequestLineId", x => x.PurchaseRequestLineId, "PurchaseRequestLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_SupplierQuotationLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "PartyMaterialReturnLines",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                PartyMaterialReturnId = table.Column<int>(type: "INTEGER", nullable: false),
                DispatchLineId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemId = table.Column<int>(type: "INTEGER", nullable: false),
                ItemCodeSnapshot = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                ItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                UnitOfMeasureSnapshot = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Quantity = table.Column<decimal>(type: "TEXT", precision: 18, scale: 3, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PartyMaterialReturnLines", x => x.Id);
                table.ForeignKey("FK_PartyMaterialReturnLines_PartyMaterialReturns_PartyMaterialReturnId", x => x.PartyMaterialReturnId, "PartyMaterialReturns", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_PartyMaterialReturnLines_DispatchLines_DispatchLineId", x => x.DispatchLineId, "DispatchLines", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_PartyMaterialReturnLines_Items_ItemId", x => x.ItemId, "Items", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_SupplierQuotations_QuotationNumber", "SupplierQuotations", "QuotationNumber", unique: true);
        migrationBuilder.CreateIndex("IX_SupplierQuotations_PurchaseRequestId_SupplierId", "SupplierQuotations", new[] { "PurchaseRequestId", "SupplierId" });
        migrationBuilder.CreateIndex("IX_SupplierQuotations_SupplierId", "SupplierQuotations", "SupplierId");
        migrationBuilder.CreateIndex("IX_SupplierQuotationLines_SupplierQuotationId", "SupplierQuotationLines", "SupplierQuotationId");
        migrationBuilder.CreateIndex("IX_SupplierQuotationLines_PurchaseRequestLineId", "SupplierQuotationLines", "PurchaseRequestLineId");
        migrationBuilder.CreateIndex("IX_SupplierQuotationLines_ItemId", "SupplierQuotationLines", "ItemId");
        migrationBuilder.CreateIndex("IX_PartyMaterialReturns_ReturnNumber", "PartyMaterialReturns", "ReturnNumber", unique: true);
        migrationBuilder.CreateIndex("IX_PartyMaterialReturns_PartyId_ReturnDate", "PartyMaterialReturns", new[] { "PartyId", "ReturnDate" });
        migrationBuilder.CreateIndex("IX_PartyMaterialReturnLines_PartyMaterialReturnId", "PartyMaterialReturnLines", "PartyMaterialReturnId");
        migrationBuilder.CreateIndex("IX_PartyMaterialReturnLines_DispatchLineId", "PartyMaterialReturnLines", "DispatchLineId");
        migrationBuilder.CreateIndex("IX_PartyMaterialReturnLines_ItemId", "PartyMaterialReturnLines", "ItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("PartyMaterialReturnLines");
        migrationBuilder.DropTable("SupplierQuotationLines");
        migrationBuilder.DropTable("PartyMaterialReturns");
        migrationBuilder.DropTable("SupplierQuotations");
    }
}
