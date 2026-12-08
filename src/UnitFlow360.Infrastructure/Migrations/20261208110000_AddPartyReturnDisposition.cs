using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261208110000_AddPartyReturnDisposition")]
public partial class AddPartyReturnDisposition : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Disposition",
            table: "PartyMaterialReturnLines",
            type: "TEXT",
            maxLength: 20,
            nullable: false,
            defaultValue: "Restock");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Disposition",
            table: "PartyMaterialReturnLines");
    }
}
