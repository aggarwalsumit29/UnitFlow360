using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Documents;
using Microsoft.Win32;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class OperationsWindow : Window
{
 private readonly PurchaseWorkflowService _purchases=new();
 private readonly FulfilmentWorkflowService _fulfilment=new();
 private readonly AuditService _audit=new();
 private readonly SalesOrderService _salesOrders=new();
 private readonly DispatchService _dispatch=new();
 private readonly ConsolidatedDispatchService _consolidatedDispatch=new();
 private readonly DatabaseMaintenanceService _maintenance=new();

 public OperationsWindow()
 {
  InitializeComponent();
  RefreshAll();
 }

 private void RefreshAll()
 {
  try {
   var d=_fulfilment.GetDashboard();
   OnHandText.Text=d.OnHand.ToString("N3",CultureInfo.CurrentCulture);
   ReservedText.Text=d.Reserved.ToString("N3",CultureInfo.CurrentCulture);
   AvailableText.Text=d.Available.ToString("N3",CultureInfo.CurrentCulture);
   LowStockText.Text=d.LowStockItems.ToString(CultureInfo.CurrentCulture);
   PendingOrdersText.Text=d.PendingOrders.ToString(CultureInfo.CurrentCulture);
   PendingPurchaseText.Text=d.PendingPurchaseOrders.ToString(CultureInfo.CurrentCulture);
   RecentDispatchText.Text=d.RecentDispatches.ToString(CultureInfo.CurrentCulture);
   RequestsGrid.ItemsSource=_purchases.GetPurchaseRequests();
   LoadItemDemand();
   LoadDispatchRegister();
   PurchaseOrdersGrid.ItemsSource=_purchases.GetPurchaseOrders();
   PackingGrid.ItemsSource=_fulfilment.GetPackingRegister();
   ReturnsGrid.ItemsSource=_fulfilment.GetReturnRegister();
   AuditGrid.ItemsSource=_audit.GetRegister();
  } catch(Exception ex) { MessageBox.Show(ex.Message,"Unable to refresh operations",MessageBoxButton.OK,MessageBoxImage.Warning); }
 }

 private void LoadItemDemand()
 {
  if(ItemDemandGrid is null)return;
  ItemDemandGrid.ItemsSource=_salesOrders.GetItemDemand(ItemDemandSearchBox?.Text);
 }
 private void ItemDemandSearch_Changed(object sender,TextChangedEventArgs e)=>LoadItemDemand();
 private void ExportItemDemand_Click(object sender,RoutedEventArgs e)
 {
  var rows=_salesOrders.GetItemDemand(ItemDemandSearchBox?.Text);
  SaveCsv(CsvExportService.ToCsv(new[]{"Item Code","Item Name","Unit","Ordered Qty","Dispatched Qty","Pending Qty","Orders"},rows.Select(x=>new[]{x.ItemCode,x.ItemName,x.Unit,x.Ordered.ToString("0.###"),x.Dispatched.ToString("0.###"),x.Pending.ToString("0.###"),x.OrderCount.ToString()})),"UnitFlow360-Item-Demand");
 }

 private void Refresh_Click(object sender,RoutedEventArgs e)=>RefreshAll();
 private void LoadDispatchRegister()
 {
  if(DispatchGrid is null)return;
  var status=(DispatchStatusFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString()??"All";
  DispatchGrid.ItemsSource=_dispatch.GetRegister(DispatchSearchBox?.Text,DispatchFromDate?.SelectedDate,DispatchToDate?.SelectedDate,DispatchPartyFilter?.Text,DispatchTransporterFilter?.Text,status);
 }
 private void DispatchTextFilter_Changed(object sender,TextChangedEventArgs e)=>LoadDispatchRegister();
 private void DispatchStatusFilter_Changed(object sender,SelectionChangedEventArgs e)=>LoadDispatchRegister();
 private void DispatchDateFilter_Changed(object sender,SelectionChangedEventArgs e)=>LoadDispatchRegister();



 private void DispatchHistory_Click(object sender,RoutedEventArgs e)
 {
  var order=Prompt("Order Dispatch History","Enter the sales order number.");
  if(order is null)return;
  try {
   var rows=_dispatch.GetOrderDispatchHistory(order.Trim());
   if(rows.Count==0){MessageBox.Show("No dispatches have been posted for this order.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);return;}
   var text=string.Join(Environment.NewLine,rows.Select(x=>$"{x.DispatchDate:dd-MMM-yyyy} | {x.DispatchNumber} | {x.ItemCode} | Sent {x.Quantity:0.###} | Remaining after dispatch {x.RemainingQuantity:0.###}"));
   MessageBox.Show(text,"Dispatch history - "+order,MessageBoxButton.OK,MessageBoxImage.Information);
  }catch(Exception ex){ShowError(ex);}
 }

 private void CreateDispatch_Click(object sender,RoutedEventArgs e)
 {
  var orders=Prompt("Create Dispatch","Enter one or more confirmed sales order numbers separated by commas.");
  if(orders is null)return;
  try {
   var orderNumbers=orders.Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
   if(orderNumbers.Length==0)throw new InvalidOperationException("Enter at least one sales order number.");
   var available=orderNumbers.SelectMany(n=>_dispatch.GetOrderLines(n)).ToList();
   var guide=string.Join(Environment.NewLine,available.Select(x=>$"Order line ID {x.SalesOrderLineId}: {x.ItemCode} - {x.ItemName}; pending {x.Pending:0.###}"));
   var value=Prompt("Dispatch Quantities","Enter ORDER LINE ID | DISPATCH QTY\nExample: 14 | 5\nAvailable lines:\n"+guide);
   if(value is null)return;
   var input=ParseRows(value,2).Select(p=>new ConsolidatedDispatchLineRequest(Int(p[0]),Decimal(p[1]))).ToList();
   var transporter=Prompt("Dispatch Details","Enter transporter name (optional).");
   if(transporter is null)return;
   var vehicle=Prompt("Dispatch Details","Enter vehicle number (optional).");
   if(vehicle is null)return;
   var lr=Prompt("Dispatch Details","Enter LR / Bilty number (optional).");
   if(lr is null)return;
   var number=_consolidatedDispatch.Create(DateTime.Today,input,transporter,vehicle,lr);
   MessageBox.Show("Dispatch posted: "+number+"\nStock and order balances have been updated.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }





 private void PrintPurchaseOrder_Click(object sender,RoutedEventArgs e)
 {
  if(PurchaseOrdersGrid.SelectedItem is not PurchaseOrderRegisterRow selected){MessageBox.Show("Select a purchase order first.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);return;}
  try {
   var p=_purchases.GetPurchaseOrderPrintDetails(selected.Number);
   var doc=new FlowDocument {PagePadding=new Thickness(40),ColumnWidth=1000};
   doc.Blocks.Add(new Paragraph(new Run("UNITFLOW360 - PURCHASE ORDER")){FontSize=20,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center});
   doc.Blocks.Add(new Paragraph(new Run($"Purchase Order: {p.Number}     Date: {p.Date:dd-MMM-yyyy}")));
   doc.Blocks.Add(new Paragraph(new Run($"Supplier: {p.Supplier} ({p.SupplierCode})     Expected: {p.ExpectedDate:dd-MMM-yyyy}")));
   var table=CreatePrintTable(new[]{"Item Code","Description","Unit","Ordered Qty","Received Qty","Unit Price"});
   foreach(var line in p.Lines)AddPrintRow(table,new[]{line.ItemCode,line.ItemName,line.Unit,line.Quantity.ToString("0.###"),line.Received.ToString("0.###"),line.UnitPrice.ToString("0.00")});
   doc.Blocks.Add(table);doc.Blocks.Add(new Paragraph(new Run("Notes: "+p.Notes)));
   PrintFlowDocument(doc,"Purchase Order "+p.Number);
  }catch(Exception ex){ShowError(ex);}
 }

 private void PrintDispatch_Click(object sender,RoutedEventArgs e)
 {
  if(DispatchGrid.SelectedItem is not DispatchRegisterRow selected){MessageBox.Show("Select a dispatch document first.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);return;}
  try {
   var d=_dispatch.GetPrintDetails(selected.DispatchNumber);
   var doc=new FlowDocument {PagePadding=new Thickness(40),ColumnWidth=1000};
   doc.Blocks.Add(new Paragraph(new Run("UNITFLOW360 - DISPATCH NOTE")){FontSize=20,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center});
   doc.Blocks.Add(new Paragraph(new Run($"Dispatch: {d.DispatchNumber}     Date: {d.DispatchDate:dd-MMM-yyyy}")));
   doc.Blocks.Add(new Paragraph(new Run($"Customer: {d.Party}")));
   doc.Blocks.Add(new Paragraph(new Run($"Transporter: {d.Transporter}     Vehicle: {d.Vehicle}     LR/Bilty: {d.LrNumber}")));
   var table=CreatePrintTable(new[]{"Order No.","Item Code","Item Name","Unit","Quantity"});
   foreach(var line in d.Lines)AddPrintRow(table,new[]{line.OrderNumber,line.ItemCode,line.ItemName,line.Unit,line.Quantity.ToString("0.###")});
   doc.Blocks.Add(table);
   doc.Blocks.Add(new Paragraph(new Run("Notes: "+d.Notes)));
   PrintFlowDocument(doc,"Dispatch "+d.DispatchNumber);
  }catch(Exception ex){ShowError(ex);}
 }
 private void PrintPacking_Click(object sender,RoutedEventArgs e)
 {
  if(PackingGrid.SelectedItem is not PackingRegisterRow selected){MessageBox.Show("Select a packing document first.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);return;}
  try {
   var d=_fulfilment.GetPackingPrintDetails(selected.Number);
   var doc=new FlowDocument {PagePadding=new Thickness(40),ColumnWidth=1000};
   doc.Blocks.Add(new Paragraph(new Run("UNITFLOW360 - PACKING SLIP")){FontSize=20,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center});
   doc.Blocks.Add(new Paragraph(new Run($"Packing No: {d.PackingNumber}     Date: {d.Date:dd-MMM-yyyy}")));
   doc.Blocks.Add(new Paragraph(new Run($"Customer: {d.Party}     Sales Order: {d.OrderNumber}")));
   doc.Blocks.Add(new Paragraph(new Run($"Packages: {d.PackageCount}     Description: {d.Description}")));
   var table=CreatePrintTable(new[]{"Item Code","Item Name","Packed Quantity"});
   foreach(var line in d.Lines)AddPrintRow(table,new[]{line.ItemCode,line.ItemName,line.Quantity.ToString("0.###")});
   doc.Blocks.Add(table);
   doc.Blocks.Add(new Paragraph(new Run("Notes: "+d.Notes)));
   PrintFlowDocument(doc,"Packing "+d.PackingNumber);
  }catch(Exception ex){ShowError(ex);}
 }
 private static System.Windows.Documents.Table CreatePrintTable(string[] headers)
 {
  var table=new System.Windows.Documents.Table {CellSpacing=0,BorderBrush=Brushes.Gray,BorderThickness=new Thickness(1)};
  foreach(var _ in headers)table.Columns.Add(new TableColumn());
  var group=new TableRowGroup();var header=new TableRow();
  foreach(var h in headers)header.Cells.Add(new TableCell(new Paragraph(new Run(h)){FontWeight=FontWeights.Bold}){Padding=new Thickness(5),BorderBrush=Brushes.Gray,BorderThickness=new Thickness(0,0,1,1),Background=new SolidColorBrush(Color.FromRgb(235,241,246))});
  group.Rows.Add(header);table.RowGroups.Add(group);return table;
 }
 private static void AddPrintRow(System.Windows.Documents.Table table,string[] values)
 {
  var row=new TableRow();foreach(var value in values)row.Cells.Add(new TableCell(new Paragraph(new Run(value))){Padding=new Thickness(5),BorderBrush=Brushes.Gray,BorderThickness=new Thickness(0,0,1,1)});
  table.RowGroups[0].Rows.Add(row);
 }
 private void PrintFlowDocument(FlowDocument document,string description)
 {
  var dialog=new PrintDialog();if(dialog.ShowDialog()!=true)return;
  document.PageWidth=dialog.PrintableAreaWidth;document.PageHeight=dialog.PrintableAreaHeight;
  dialog.PrintDocument(((IDocumentPaginatorSource)document).DocumentPaginator,description);
 }

 private void ExportRequests_Click(object sender,RoutedEventArgs e)
 {
  var rows=_purchases.GetPurchaseRequests();
  SaveCsv(CsvExportService.ToCsv(new[]{"Request No","Date","Status","Lines","Requested Qty","Ordered Qty"},rows.Select(x=>new[]{x.Number,x.Date.ToString("yyyy-MM-dd"),x.Status,x.Lines.ToString(),x.Requested.ToString("0.###"),x.Ordered.ToString("0.###")})),"UnitFlow360-Purchase-Requests");
 }
 private void ExportPurchaseOrders_Click(object sender,RoutedEventArgs e)
 {
  var rows=_purchases.GetPurchaseOrders();
  SaveCsv(CsvExportService.ToCsv(new[]{"PO No","Date","Supplier","Status","Lines","Ordered Qty","Received Qty","Pending Qty"},rows.Select(x=>new[]{x.Number,x.Date.ToString("yyyy-MM-dd"),x.Supplier,x.Status,x.Lines.ToString(),x.Ordered.ToString("0.###"),x.Received.ToString("0.###"),x.Pending.ToString("0.###")})),"UnitFlow360-Purchase-Orders");
 }
 private void ExportOperationsDispatch_Click(object sender,RoutedEventArgs e)
 {
  var status=(DispatchStatusFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString()??"All";
  var rows=_dispatch.GetRegister(DispatchSearchBox?.Text,DispatchFromDate?.SelectedDate,DispatchToDate?.SelectedDate,DispatchPartyFilter?.Text,DispatchTransporterFilter?.Text,status);
  SaveCsv(CsvExportService.ToCsv(new[]{"Dispatch No","Date","Party Code","Party","Transporter","Vehicle","LR","Lines","Qty","Status"},rows.Select(x=>new[]{x.DispatchNumber,x.DispatchDate.ToString("yyyy-MM-dd"),x.PartyCode,x.PartyName,x.Transporter,x.VehicleNumber,x.LrNumber,x.LineCount.ToString(),x.TotalQuantity.ToString("0.###"),x.Status})),"UnitFlow360-Dispatch");
 }
 private void ExportPacking_Click(object sender,RoutedEventArgs e)
 {
  var rows=_fulfilment.GetPackingRegister();
  SaveCsv(CsvExportService.ToCsv(new[]{"Packing No","Date","Order No","Party","Packages","Lines","Qty","Status"},rows.Select(x=>new[]{x.Number,x.Date.ToString("yyyy-MM-dd"),x.OrderNumber,x.Party,x.Packages.ToString(),x.Lines.ToString(),x.Quantity.ToString("0.###"),x.Status})),"UnitFlow360-Packing");
 }
 private void ExportReturns_Click(object sender,RoutedEventArgs e)
 {
  var rows=_fulfilment.GetReturnRegister();
  SaveCsv(CsvExportService.ToCsv(new[]{"Return No","Date","Dispatch No","Reason","Status","Qty"},rows.Select(x=>new[]{x.Number,x.Date.ToString("yyyy-MM-dd"),x.DispatchNumber,x.Reason,x.Status,x.Quantity.ToString("0.###")})),"UnitFlow360-Returns");
 }
 private void ExportAudit_Click(object sender,RoutedEventArgs e)
 {
  var rows=_audit.GetRegister();
  SaveCsv(CsvExportService.ToCsv(new[]{"Date","User","Action","Entity Type","Entity Key","Details"},rows.Select(x=>new[]{x.Date.ToString("yyyy-MM-dd HH:mm:ss"),x.User,x.Action,x.EntityType,x.EntityKey,x.Details})),"UnitFlow360-Audit");
 }
 private void SaveCsv(string csv,string fileName)
 {
  var dialog=new SaveFileDialog {Title="Export operations register",Filter="CSV files (*.csv)|*.csv",DefaultExt=".csv",AddExtension=true,FileName=fileName+"-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".csv"};
  if(dialog.ShowDialog(this)!=true)return;
  try {File.WriteAllText(dialog.FileName,csv,new System.Text.UTF8Encoding(true));MessageBox.Show("CSV exported successfully.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);}
  catch(Exception ex){ShowError(ex);}
 }


 private void RestoreBackup_Click(object sender,RoutedEventArgs e)
 {
  var dialog=new OpenFileDialog {Title="Select a verified UnitFlow360 backup",Filter="SQLite database backup (*.db)|*.db|All files (*.*)|*.*",CheckFileExists=true};
  if(dialog.ShowDialog(this)!=true)return;
  if(MessageBox.Show("Restore this backup? Current data will be replaced. A safety copy of the current database will be created first.","Confirm database restore",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
  try {
   var safety=_maintenance.RestoreBackup(dialog.FileName);
   MessageBox.Show("Backup restored and integrity verified.\nSafety copy of the previous database:\n"+safety+"\n\nClose and reopen UnitFlow360 before continuing.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
  }catch(Exception ex){ShowError(ex);}
 }

 private void CheckIntegrity_Click(object sender,RoutedEventArgs e)
 {
  try {
   var result=_maintenance.CheckCurrentDatabase();
   MessageBox.Show($"Database integrity: {(result.IsHealthy?"OK":"ATTENTION")}\nSQLite: {result.IntegrityResult}\nForeign key violations: {result.ForeignKeyViolations}","UnitFlow360",MessageBoxButton.OK,result.IsHealthy?MessageBoxImage.Information:MessageBoxImage.Warning);
  } catch(Exception ex){ShowError(ex);}
 }
 private void CreateBackup_Click(object sender,RoutedEventArgs e)
 {
  var dialog=new SaveFileDialog {Title="Create UnitFlow360 database backup",Filter="SQLite database backup (*.db)|*.db",DefaultExt=".db",AddExtension=true,FileName="UnitFlow360-Backup-"+DateTime.Now.ToString("yyyyMMdd-HHmm")+".db"};
  if(dialog.ShowDialog(this)!=true)return;
  try {var path=_maintenance.CreateBackup(dialog.FileName);MessageBox.Show("Backup created and verified:\n"+path,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);}
  catch(Exception ex){ShowError(ex);}
 }

 private void NewRequest_Click(object sender,RoutedEventArgs e)
 {
  var value=Prompt("New Purchase Request","Enter one item per line in this format: ITEM CODE | QUANTITY\nExample: RM-001 | 25\nUse item codes from the Item Master.");
  if(value is null)return;
  try {
   var items=GetItemsByCode();
   var lines=ParseRows(value,2).Select(p=>new PurchaseRequestLineInput(FindItem(items,p[0]),Decimal(p[1]))).ToList();
   var number=_purchases.CreatePurchaseRequest(DateTime.Today,lines);
   MessageBox.Show("Purchase request created: "+number,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }


 private void RecordQuotation_Click(object sender,RoutedEventArgs e)
 {
  var request=Prompt("Supplier Quotation","Enter the Purchase Request number.");
  if(request is null)return;
  var supplierCode=Prompt("Supplier Quotation","Enter supplier code.");
  if(supplierCode is null)return;
  var value=Prompt("Quotation Lines","Enter ITEM CODE | QUANTITY | UNIT PRICE | TAX % | FREIGHT PER UNIT\nExample: RM-001 | 25 | 18.50 | 5 | 1.25");
  if(value is null)return;
  try {
   using var db=DatabaseBootstrapper.CreateDbContext();
   var supplier=db.Suppliers.SingleOrDefault(x=>x.Code.ToLower()==supplierCode.Trim().ToLower()&&x.IsActive)??throw new InvalidOperationException("Active supplier code not found.");
   var items=GetItemsByCode();
   var lines=ParseRows(value,5).Select(p=>new QuotationLineInput(FindItem(items,p[0]),Decimal(p[1]),Decimal(p[2]),Decimal(p[3]),Decimal(p[4]))).ToList();
   var number=_purchases.RecordQuotation(request.Trim(),supplier.Id,DateTime.Today,null,lines);
   MessageBox.Show("Supplier quotation recorded: "+number,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void CompareQuotes_Click(object sender,RoutedEventArgs e)
 {
  var request=Prompt("Compare Supplier Quotes","Enter the Purchase Request number.");
  if(request is null)return;
  try {
   var quotes=_purchases.CompareQuotations(request.Trim());
   if(quotes.Count==0){MessageBox.Show("No supplier quotations have been recorded for this request.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);return;}
   var summary=string.Join(Environment.NewLine,quotes.Select(q=>$"ID {q.QuotationId} | {q.QuotationNumber} | {q.Supplier} | Total {q.Total:N2} | Valid until {q.ValidUntil:dd-MMM-yyyy}"));
   MessageBox.Show(summary,"Quotation comparison (lowest total first)",MessageBoxButton.OK,MessageBoxImage.Information);
   var idText=Prompt("Create Purchase Order","Enter the quotation ID to convert into a purchase order, or Cancel to leave unchanged.\n"+summary);
   if(idText is null)return;
   var number=_purchases.CreatePurchaseOrderFromQuotation(Int(idText),DateTime.Today,null);
   MessageBox.Show("Purchase order created from selected quotation: "+number,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void ReverseReceipt_Click(object sender,RoutedEventArgs e)
 {
  var number=Prompt("Reverse Goods Receipt","Enter the GRN number to reverse.");
  if(number is null)return;
  var reason=Prompt("Reversal Reason","Enter why this goods receipt must be reversed.");
  if(reason is null)return;
  try {
   _purchases.ReverseGoodsReceipt(number.Trim(),reason);
   MessageBox.Show("Goods receipt reversed. The system checks later stock issues before allowing reversal.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void NewPurchaseOrder_Click(object sender,RoutedEventArgs e)
 {
  var supplierCode=Prompt("New Purchase Order","Enter supplier code exactly as shown in Supplier Master.");
  if(supplierCode is null)return;
  var value=Prompt("Purchase Order Items","Enter one item per line: ITEM CODE | QUANTITY | UNIT PRICE\nExample: RM-001 | 25 | 18.50");
  if(value is null)return;
  try {
   using var db=DatabaseBootstrapper.CreateDbContext();
   var supplier=db.Suppliers.SingleOrDefault(x=>x.Code.ToLower()==supplierCode.Trim().ToLower()&&x.IsActive)??throw new InvalidOperationException("Active supplier code not found.");
   var items=GetItemsByCode();
   var lines=ParseRows(value,3).Select(p=>new PurchaseOrderLineInput(FindItem(items,p[0]),Decimal(p[1]),Decimal(p[2]))).ToList();
   var number=_purchases.CreatePurchaseOrder(supplier.Id,DateTime.Today,null,lines);
   MessageBox.Show("Purchase order created: "+number,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void ReceiveGoods_Click(object sender,RoutedEventArgs e)
 {
  var po=Prompt("Receive Goods","Enter the Purchase Order number (example PO-2026-000001).");
  if(po is null)return;
  try {
   var lines=_purchases.GetPurchaseOrderLines(po.Trim());
   var guide=string.Join(Environment.NewLine,lines.Select(x=>$"Line ID {x.Id}: {x.ItemCode} - {x.ItemName}; pending {x.Pending:0.###}"));
   var value=Prompt("Goods Receipt Lines","Enter PO LINE ID | RECEIVED QTY | REJECTED QTY | CONDITION\nExample: 12 | 20 | 2 | Mixed\nPending lines:\n"+guide);
   if(value is null)return;
   var input=ParseRows(value,4).Select(p=>new GoodsReceiptLineInput(Int(p[0]),Decimal(p[1]),Decimal(p[2]),p[3])).ToList();
   var number=_purchases.ReceiveGoods(po.Trim(),DateTime.Today,input);
   MessageBox.Show("Goods receipt posted: "+number+"\nAccepted quantities have been added to stock.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void PackOrder_Click(object sender,RoutedEventArgs e)
 {
  var order=Prompt("Pack Customer Order","Enter the sales order number (example SO-2026-000001).");
  if(order is null)return;
  try {
   var lines=_fulfilment.GetPackableOrderLines(order.Trim());
   var guide=string.Join(Environment.NewLine,lines.Select(x=>$"Line ID {x.Id}: {x.ItemCode} - {x.ItemName}; pending {x.Pending:0.###}"));
   var value=Prompt("Packing Quantities","Enter ORDER LINE ID | PACKED QTY\nExample: 8 | 10\nPending lines:\n"+guide);
   if(value is null)return;
   var packageText=Prompt("Package Count","Enter total number of packages.");
   if(packageText is null)return;
   var input=ParseRows(value,2).Select(p=>new PackingLineInput(Int(p[0]),Decimal(p[1]))).ToList();
   var number=_fulfilment.CreatePacking(order.Trim(),DateTime.Today,input,Int(packageText));
   MessageBox.Show("Packing document created: "+number,"UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private void RecordReturn_Click(object sender,RoutedEventArgs e)
 {
  var dispatch=Prompt("Customer Return","Enter the original dispatch number (example DSP-2026-000001).");
  if(dispatch is null)return;
  try {
   var lines=_fulfilment.GetReturnableDispatchLines(dispatch.Trim());
   var guide=string.Join(Environment.NewLine,lines.Select(x=>$"Dispatch line ID {x.Id}: {x.ItemCode} - {x.ItemName}; dispatched {x.Dispatched:0.###}; returned {x.Returned:0.###}"));
   var reason=Prompt("Return Reason","Enter the reason for return.");
   if(reason is null)return;
   var value=Prompt("Returned Items","Enter DISPATCH LINE ID | RETURN QTY | USABLE/DAMAGED/REJECTED\nExample: 21 | 2 | Usable\nDispatch lines:\n"+guide);
   if(value is null)return;
   var input=ParseRows(value,3).Select(p=>new ReturnLineInput(Int(p[0]),Decimal(p[1]),p[2])).ToList();
   var number=_fulfilment.RecordCustomerReturn(dispatch.Trim(),DateTime.Today,reason,input);
   MessageBox.Show("Customer return recorded: "+number+"\nOnly Usable quantities are added back to inventory.","UnitFlow360",MessageBoxButton.OK,MessageBoxImage.Information);
   RefreshAll();
  } catch(Exception ex){ShowError(ex);}
 }

 private Dictionary<string,int> GetItemsByCode()
 {
  using var db=DatabaseBootstrapper.CreateDbContext();
  return db.Items.Where(x=>x.IsActive).ToDictionary(x=>x.Code.Trim().ToUpperInvariant(),x=>x.Id);
 }
 private static int FindItem(Dictionary<string,int> items,string code)=>items.TryGetValue(code.Trim().ToUpperInvariant(),out var id)?id:throw new InvalidOperationException("Item code not found or inactive: "+code);
 private static List<string[]> ParseRows(string value,int columns)
 {
  var rows=value.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)
   .Where(x=>!x.TrimStart().StartsWith("#"))
   .Select(x=>x.Split('|').Select(p=>p.Trim()).ToArray()).ToList();
  if(rows.Count==0||rows.Any(x=>x.Length!=columns))throw new InvalidOperationException($"Enter data in {columns} columns separated by |, one record per line.");
  return rows;
 }
 private static decimal Decimal(string value)=>decimal.TryParse(value,NumberStyles.Number,CultureInfo.InvariantCulture,out var x)?x:throw new InvalidOperationException("Invalid number: "+value);
 private static int Int(string value)=>int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out var x)?x:throw new InvalidOperationException("Invalid whole number: "+value);
 private static void ShowError(Exception ex)=>MessageBox.Show(ex.Message,"Operation could not be completed",MessageBoxButton.OK,MessageBoxImage.Warning);

 private string? Prompt(string title,string instructions)
 {
  var dialog=new Window {Title=title,Owner=this,Width=650,Height=440,MinWidth=520,MinHeight=340,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.CanResize,Background=Brushes.White};
  var root=new Grid {Margin=new Thickness(18)};
  root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
  root.RowDefinitions.Add(new RowDefinition {Height=new GridLength(1,GridUnitType.Star)});
  root.RowDefinitions.Add(new RowDefinition {Height=GridLength.Auto});
  var label=new TextBlock {Text=instructions,TextWrapping=TextWrapping.Wrap,Foreground=Brushes.DarkSlateGray,Margin=new Thickness(0,0,0,10)};
  Grid.SetRow(label,0);root.Children.Add(label);
  var box=new TextBox {AcceptsReturn=true,AcceptsTab=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,FontFamily=new FontFamily("Consolas"),FontSize=13,Padding=new Thickness(8)};
  Grid.SetRow(box,1);root.Children.Add(box);
  var buttons=new StackPanel {Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
  var ok=new Button {Content="Continue",Padding=new Thickness(18,8,18,8),MinWidth=100,IsDefault=true,Background=new SolidColorBrush(Color.FromRgb(23,107,135)),Foreground=Brushes.White,BorderThickness=new Thickness(0)};
  var cancel=new Button {Content="Cancel",Padding=new Thickness(18,8,18,8),MinWidth=90,Margin=new Thickness(8,0,0,0),IsCancel=true};
  ok.Click+=(s,e)=>{dialog.DialogResult=true;};
  buttons.Children.Add(ok);buttons.Children.Add(cancel);Grid.SetRow(buttons,2);root.Children.Add(buttons);
  dialog.Content=root;
  return dialog.ShowDialog()==true?box.Text:null;
 }
}