using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;
#nullable disable
namespace UnitFlow360.Infrastructure.Migrations;
[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206170000_ItemPreferredSupplier")]
public partial class ItemPreferredSupplier : Migration
{
 protected override void Up(MigrationBuilder m) {
  m.AddColumn<int>(name:"PreferredSupplierId",table:"Items",type:"INTEGER",nullable:true);
  m.CreateIndex(name:"IX_Items_PreferredSupplierId",table:"Items",column:"PreferredSupplierId");
  m.AddForeignKey(name:"FK_Items_Suppliers_PreferredSupplierId",table:"Items",column:"PreferredSupplierId",principalTable:"Suppliers",principalColumn:"Id",onDelete:ReferentialAction.SetNull);
 }
 protected override void Down(MigrationBuilder m) {
  m.DropForeignKey(name:"FK_Items_Suppliers_PreferredSupplierId",table:"Items");
  m.DropIndex(name:"IX_Items_PreferredSupplierId",table:"Items");
  m.DropColumn(name:"PreferredSupplierId",table:"Items");
 }
}