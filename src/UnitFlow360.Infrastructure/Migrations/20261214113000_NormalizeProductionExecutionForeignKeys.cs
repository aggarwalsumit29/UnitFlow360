using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable

namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261214113000_NormalizeProductionExecutionForeignKeys")]
public partial class NormalizeProductionExecutionForeignKeys : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrde~",
            table: "ProductionExecutionDocuments");

        migrationBuilder.DropForeignKey(
            name: "FK_ProductionExecutionLines_ProductionExecutionDocuments_Produc~",
            table: "ProductionExecutionLines");

        migrationBuilder.AddForeignKey(
            name: "FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrderId",
            table: "ProductionExecutionDocuments",
            column: "ProductionOrderId",
            principalTable: "ProductionOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_ProductionExecutionLines_ProductionExecutionDocuments_ProductionExecutionDocumentId",
            table: "ProductionExecutionLines",
            column: "ProductionExecutionDocumentId",
            principalTable: "ProductionExecutionDocuments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrderId",
            table: "ProductionExecutionDocuments");

        migrationBuilder.DropForeignKey(
            name: "FK_ProductionExecutionLines_ProductionExecutionDocuments_ProductionExecutionDocumentId",
            table: "ProductionExecutionLines");

        migrationBuilder.AddForeignKey(
            name: "FK_ProductionExecutionDocuments_ProductionOrders_ProductionOrde~",
            table: "ProductionExecutionDocuments",
            column: "ProductionOrderId",
            principalTable: "ProductionOrders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_ProductionExecutionLines_ProductionExecutionDocuments_Produc~",
            table: "ProductionExecutionLines",
            column: "ProductionExecutionDocumentId",
            principalTable: "ProductionExecutionDocuments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
