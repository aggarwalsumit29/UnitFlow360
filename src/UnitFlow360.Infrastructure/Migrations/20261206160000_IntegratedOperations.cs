using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using UnitFlow360.Infrastructure.Data;

#nullable disable
namespace UnitFlow360.Infrastructure.Migrations;

[DbContext(typeof(UnitFlow360DbContext))]
[Migration("20261206160000_IntegratedOperations")]
public partial class IntegratedOperations : Migration
{
 protected override void Up(MigrationBuilder m)
 {
  m.Sql("""
CREATE TABLE "PurchaseRequests" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseRequests" PRIMARY KEY AUTOINCREMENT,
 "RequestNumber" TEXT NOT NULL, "RequestDate" TEXT NOT NULL, "Status" TEXT NOT NULL,
 "Notes" TEXT NULL, "CreatedAtUtc" TEXT NOT NULL);
CREATE UNIQUE INDEX "IX_PurchaseRequests_RequestNumber" ON "PurchaseRequests"("RequestNumber");
CREATE TABLE "PurchaseRequestLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseRequestLines" PRIMARY KEY AUTOINCREMENT,
 "PurchaseRequestId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL,
 "ItemCodeSnapshot" TEXT NOT NULL, "ItemNameSnapshot" TEXT NOT NULL, "UnitSnapshot" TEXT NOT NULL,
 "Quantity" TEXT NOT NULL, "OrderedQuantity" TEXT NOT NULL,
 CONSTRAINT "FK_PurchaseRequestLines_PurchaseRequests_PurchaseRequestId" FOREIGN KEY ("PurchaseRequestId") REFERENCES "PurchaseRequests"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_PurchaseRequestLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_PurchaseRequestLines_PurchaseRequestId" ON "PurchaseRequestLines"("PurchaseRequestId");
CREATE INDEX "IX_PurchaseRequestLines_ItemId" ON "PurchaseRequestLines"("ItemId");
CREATE TABLE "SupplierQuotations" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_SupplierQuotations" PRIMARY KEY AUTOINCREMENT,
 "QuotationNumber" TEXT NOT NULL, "PurchaseRequestId" INTEGER NOT NULL, "SupplierId" INTEGER NOT NULL,
 "SupplierNameSnapshot" TEXT NOT NULL, "QuotationDate" TEXT NOT NULL, "ValidUntil" TEXT NULL,
 "Status" TEXT NOT NULL, "Notes" TEXT NULL,
 CONSTRAINT "FK_SupplierQuotations_PurchaseRequests_PurchaseRequestId" FOREIGN KEY ("PurchaseRequestId") REFERENCES "PurchaseRequests"("Id") ON DELETE RESTRICT,
 CONSTRAINT "FK_SupplierQuotations_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers"("Id") ON DELETE RESTRICT);
CREATE UNIQUE INDEX "IX_SupplierQuotations_QuotationNumber" ON "SupplierQuotations"("QuotationNumber");
CREATE INDEX "IX_SupplierQuotations_PurchaseRequestId" ON "SupplierQuotations"("PurchaseRequestId");
CREATE INDEX "IX_SupplierQuotations_SupplierId" ON "SupplierQuotations"("SupplierId");
CREATE TABLE "SupplierQuotationLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_SupplierQuotationLines" PRIMARY KEY AUTOINCREMENT,
 "SupplierQuotationId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL,
 "Quantity" TEXT NOT NULL, "UnitPrice" TEXT NOT NULL, "TaxPercent" TEXT NOT NULL, "FreightPerUnit" TEXT NOT NULL,
 CONSTRAINT "FK_SupplierQuotationLines_SupplierQuotations_SupplierQuotationId" FOREIGN KEY ("SupplierQuotationId") REFERENCES "SupplierQuotations"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_SupplierQuotationLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_SupplierQuotationLines_SupplierQuotationId" ON "SupplierQuotationLines"("SupplierQuotationId");
CREATE INDEX "IX_SupplierQuotationLines_ItemId" ON "SupplierQuotationLines"("ItemId");
CREATE TABLE "PurchaseOrders" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseOrders" PRIMARY KEY AUTOINCREMENT,
 "PurchaseOrderNumber" TEXT NOT NULL, "SupplierId" INTEGER NOT NULL,
 "SupplierCodeSnapshot" TEXT NOT NULL, "SupplierNameSnapshot" TEXT NOT NULL,
 "OrderDate" TEXT NOT NULL, "ExpectedDate" TEXT NULL, "Status" TEXT NOT NULL,
 "SupplierInvoiceReference" TEXT NULL, "Notes" TEXT NULL, "CreatedAtUtc" TEXT NOT NULL,
 CONSTRAINT "FK_PurchaseOrders_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers"("Id") ON DELETE RESTRICT);
CREATE UNIQUE INDEX "IX_PurchaseOrders_PurchaseOrderNumber" ON "PurchaseOrders"("PurchaseOrderNumber");
CREATE INDEX "IX_PurchaseOrders_SupplierId" ON "PurchaseOrders"("SupplierId");
CREATE TABLE "PurchaseOrderLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PurchaseOrderLines" PRIMARY KEY AUTOINCREMENT,
 "PurchaseOrderId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL,
 "ItemCodeSnapshot" TEXT NOT NULL, "ItemNameSnapshot" TEXT NOT NULL, "UnitSnapshot" TEXT NOT NULL,
 "OrderedQuantity" TEXT NOT NULL, "ReceivedQuantity" TEXT NOT NULL, "RejectedQuantity" TEXT NOT NULL, "UnitPrice" TEXT NOT NULL,
 CONSTRAINT "FK_PurchaseOrderLines_PurchaseOrders_PurchaseOrderId" FOREIGN KEY ("PurchaseOrderId") REFERENCES "PurchaseOrders"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_PurchaseOrderLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_PurchaseOrderLines_PurchaseOrderId" ON "PurchaseOrderLines"("PurchaseOrderId");
CREATE INDEX "IX_PurchaseOrderLines_ItemId" ON "PurchaseOrderLines"("ItemId");
CREATE TABLE "GoodsReceipts" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_GoodsReceipts" PRIMARY KEY AUTOINCREMENT,
 "ReceiptNumber" TEXT NOT NULL, "PurchaseOrderId" INTEGER NOT NULL, "ReceiptDate" TEXT NOT NULL,
 "SupplierInvoiceNumber" TEXT NULL, "SupplierInvoiceDate" TEXT NULL, "Status" TEXT NOT NULL,
 "Notes" TEXT NULL, "CreatedAtUtc" TEXT NOT NULL,
 CONSTRAINT "FK_GoodsReceipts_PurchaseOrders_PurchaseOrderId" FOREIGN KEY ("PurchaseOrderId") REFERENCES "PurchaseOrders"("Id") ON DELETE RESTRICT);
CREATE UNIQUE INDEX "IX_GoodsReceipts_ReceiptNumber" ON "GoodsReceipts"("ReceiptNumber");
CREATE INDEX "IX_GoodsReceipts_PurchaseOrderId" ON "GoodsReceipts"("PurchaseOrderId");
CREATE TABLE "GoodsReceiptLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_GoodsReceiptLines" PRIMARY KEY AUTOINCREMENT,
 "GoodsReceiptId" INTEGER NOT NULL, "PurchaseOrderLineId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL,
 "ReceivedQuantity" TEXT NOT NULL, "RejectedQuantity" TEXT NOT NULL, "Condition" TEXT NOT NULL, "InspectionNotes" TEXT NULL,
 CONSTRAINT "FK_GoodsReceiptLines_GoodsReceipts_GoodsReceiptId" FOREIGN KEY ("GoodsReceiptId") REFERENCES "GoodsReceipts"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_GoodsReceiptLines_PurchaseOrderLines_PurchaseOrderLineId" FOREIGN KEY ("PurchaseOrderLineId") REFERENCES "PurchaseOrderLines"("Id") ON DELETE RESTRICT,
 CONSTRAINT "FK_GoodsReceiptLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_GoodsReceiptLines_GoodsReceiptId" ON "GoodsReceiptLines"("GoodsReceiptId");
CREATE INDEX "IX_GoodsReceiptLines_PurchaseOrderLineId" ON "GoodsReceiptLines"("PurchaseOrderLineId");
CREATE INDEX "IX_GoodsReceiptLines_ItemId" ON "GoodsReceiptLines"("ItemId");
CREATE TABLE "PackingDocuments" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PackingDocuments" PRIMARY KEY AUTOINCREMENT,
 "PackingNumber" TEXT NOT NULL, "SalesOrderId" INTEGER NOT NULL, "PackingDate" TEXT NOT NULL,
 "PackageCount" INTEGER NOT NULL, "PackageDescription" TEXT NULL, "Status" TEXT NOT NULL, "Notes" TEXT NULL,
 CONSTRAINT "FK_PackingDocuments_SalesOrders_SalesOrderId" FOREIGN KEY ("SalesOrderId") REFERENCES "SalesOrders"("Id") ON DELETE RESTRICT);
CREATE UNIQUE INDEX "IX_PackingDocuments_PackingNumber" ON "PackingDocuments"("PackingNumber");
CREATE INDEX "IX_PackingDocuments_SalesOrderId" ON "PackingDocuments"("SalesOrderId");
CREATE TABLE "PackingLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_PackingLines" PRIMARY KEY AUTOINCREMENT,
 "PackingDocumentId" INTEGER NOT NULL, "SalesOrderLineId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL, "Quantity" TEXT NOT NULL,
 CONSTRAINT "FK_PackingLines_PackingDocuments_PackingDocumentId" FOREIGN KEY ("PackingDocumentId") REFERENCES "PackingDocuments"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_PackingLines_SalesOrderLines_SalesOrderLineId" FOREIGN KEY ("SalesOrderLineId") REFERENCES "SalesOrderLines"("Id") ON DELETE RESTRICT,
 CONSTRAINT "FK_PackingLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_PackingLines_PackingDocumentId" ON "PackingLines"("PackingDocumentId");
CREATE INDEX "IX_PackingLines_SalesOrderLineId" ON "PackingLines"("SalesOrderLineId");
CREATE INDEX "IX_PackingLines_ItemId" ON "PackingLines"("ItemId");
CREATE TABLE "CustomerReturns" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerReturns" PRIMARY KEY AUTOINCREMENT,
 "ReturnNumber" TEXT NOT NULL, "DispatchDocumentId" INTEGER NOT NULL, "ReturnDate" TEXT NOT NULL,
 "Reason" TEXT NOT NULL, "Status" TEXT NOT NULL, "Notes" TEXT NULL, "CreatedAtUtc" TEXT NOT NULL,
 CONSTRAINT "FK_CustomerReturns_DispatchDocuments_DispatchDocumentId" FOREIGN KEY ("DispatchDocumentId") REFERENCES "DispatchDocuments"("Id") ON DELETE RESTRICT);
CREATE UNIQUE INDEX "IX_CustomerReturns_ReturnNumber" ON "CustomerReturns"("ReturnNumber");
CREATE INDEX "IX_CustomerReturns_DispatchDocumentId" ON "CustomerReturns"("DispatchDocumentId");
CREATE TABLE "CustomerReturnLines" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_CustomerReturnLines" PRIMARY KEY AUTOINCREMENT,
 "CustomerReturnId" INTEGER NOT NULL, "DispatchLineId" INTEGER NOT NULL, "ItemId" INTEGER NOT NULL,
 "Quantity" TEXT NOT NULL, "Disposition" TEXT NOT NULL, "InspectionNotes" TEXT NULL,
 CONSTRAINT "FK_CustomerReturnLines_CustomerReturns_CustomerReturnId" FOREIGN KEY ("CustomerReturnId") REFERENCES "CustomerReturns"("Id") ON DELETE CASCADE,
 CONSTRAINT "FK_CustomerReturnLines_DispatchLines_DispatchLineId" FOREIGN KEY ("DispatchLineId") REFERENCES "DispatchLines"("Id") ON DELETE RESTRICT,
 CONSTRAINT "FK_CustomerReturnLines_Items_ItemId" FOREIGN KEY ("ItemId") REFERENCES "Items"("Id") ON DELETE RESTRICT);
CREATE INDEX "IX_CustomerReturnLines_CustomerReturnId" ON "CustomerReturnLines"("CustomerReturnId");
CREATE INDEX "IX_CustomerReturnLines_DispatchLineId" ON "CustomerReturnLines"("DispatchLineId");
CREATE INDEX "IX_CustomerReturnLines_ItemId" ON "CustomerReturnLines"("ItemId");
CREATE TABLE "AuditEntries" (
 "Id" INTEGER NOT NULL CONSTRAINT "PK_AuditEntries" PRIMARY KEY AUTOINCREMENT,
 "OccurredAtUtc" TEXT NOT NULL, "Action" TEXT NOT NULL, "EntityType" TEXT NOT NULL,
 "EntityKey" TEXT NOT NULL, "Details" TEXT NULL, "UserName" TEXT NOT NULL);
CREATE INDEX "IX_AuditEntries_OccurredAtUtc" ON "AuditEntries"("OccurredAtUtc");
""");
 }
 protected override void Down(MigrationBuilder m)
 {
  foreach (var table in new[] { "CustomerReturnLines","CustomerReturns","PackingLines","PackingDocuments","GoodsReceiptLines","GoodsReceipts","PurchaseOrderLines","PurchaseOrders","SupplierQuotationLines","SupplierQuotations","PurchaseRequestLines","PurchaseRequests","AuditEntries" })
   m.DropTable(table);
 }
}