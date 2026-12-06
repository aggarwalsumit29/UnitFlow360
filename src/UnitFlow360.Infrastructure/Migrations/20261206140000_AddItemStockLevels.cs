using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206140000_AddItemStockLevels")]
public partial class AddItemStockLevels : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "ReorderLevel", table: "Items", type: "TEXT",
            precision: 18, scale: 3, nullable: false, defaultValue: 0m);
        migrationBuilder.AddColumn<decimal>(
            name: "TargetStockLevel", table: "Items", type: "TEXT",
            precision: 18, scale: 3, nullable: false, defaultValue: 0m);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ReorderLevel", table: "Items");
        migrationBuilder.DropColumn(name: "TargetStockLevel", table: "Items");
    }
}