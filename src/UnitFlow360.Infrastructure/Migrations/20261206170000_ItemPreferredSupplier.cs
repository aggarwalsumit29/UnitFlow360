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
 }
 protected override void Down(MigrationBuilder m) {
  m.DropIndex(name:"IX_Items_PreferredSupplierId",table:"Items");
  m.DropColumn(name:"PreferredSupplierId",table:"Items");
 }
}