using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261212100000_AddDispatchStatusHistory")]
public partial class AddDispatchStatusHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "DispatchStatusUpdates",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false).Annotation("Sqlite:Autoincrement", true),
                DispatchDocumentId = table.Column<int>(type: "INTEGER", nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReceivedBy = table.Column<string>(type: "TEXT", maxLength: 150, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DispatchStatusUpdates", x => x.Id);
                table.ForeignKey("FK_DispatchStatusUpdates_DispatchDocuments_DispatchDocumentId",
                    x => x.DispatchDocumentId, "DispatchDocuments", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_DispatchStatusUpdates_DispatchDocumentId_UpdatedAtUtc",
            "DispatchStatusUpdates", new[] { "DispatchDocumentId", "UpdatedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "DispatchStatusUpdates");
    }
}
