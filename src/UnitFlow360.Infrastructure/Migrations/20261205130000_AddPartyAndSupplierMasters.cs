using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261205130000_AddPartyAndSupplierMasters")]
public partial class AddPartyAndSupplierMasters : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Parties",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                ContactPerson = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                Email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                BillingAddress = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                ShippingAddress = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                GstNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                DefaultDiscountPercent = table.Column<decimal>(type: "TEXT", precision: 5, scale: 2, nullable: false),
                TransporterName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                PriceListName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Parties", x => x.Id));

        migrationBuilder.CreateTable(
            name: "Suppliers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                Code = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                ContactPerson = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Phone = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                Email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                Address = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                GstNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                PaymentTerms = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                ExpectedLeadTimeDays = table.Column<int>(type: "INTEGER", nullable: true),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_Suppliers", x => x.Id));

        migrationBuilder.CreateIndex("IX_Parties_Code", "Parties", "Code", unique: true);
        migrationBuilder.CreateIndex("IX_Suppliers_Code", "Suppliers", "Code", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "Parties");
        migrationBuilder.DropTable(name: "Suppliers");
    }
}
