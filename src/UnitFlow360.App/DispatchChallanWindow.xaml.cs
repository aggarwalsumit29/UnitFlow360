using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using UnitFlow360.Infrastructure.Services;

namespace UnitFlow360.App;

public partial class DispatchChallanWindow : Window
{
    private readonly FlowDocument _document;

    public DispatchChallanWindow(DispatchChallanData data)
    {
        InitializeComponent();
        DocumentTitle.Text = $"Dispatch Challan — {data.DispatchNumber}";
        _document = BuildDocument(data);
        PreviewViewer.Document = _document;
    }

    private static FlowDocument BuildDocument(DispatchChallanData data)
    {
        var document = new FlowDocument
        {
            PageWidth = 793.7,
            PageHeight = 1122.5,
            PagePadding = new Thickness(42),
            ColumnWidth = double.PositiveInfinity,
            FontFamily = new FontFamily("Arial"),
            FontSize = 11,
            Background = Brushes.White
        };

        var heading = new Paragraph(new Run("UNITFLOW360 — DISPATCH CHALLAN"))
        {
            FontSize = 18, FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 5)
        };
        document.Blocks.Add(heading);
        document.Blocks.Add(new Paragraph(new Run("Goods dispatch document"))
        {
            TextAlignment = TextAlignment.Center, Foreground = Brushes.DimGray,
            Margin = new Thickness(0, 0, 0, 18)
        });

        var details = new Table { CellSpacing = 0 };
        details.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        details.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        var group = new TableRowGroup();
        details.RowGroups.Add(group);
        AddDetailRow(group, "Dispatch No.", data.DispatchNumber, "Dispatch Date", data.DispatchDate.ToString("dd-MMM-yyyy"));
        AddDetailRow(group, "Customer", $"{data.PartyName} ({data.PartyCode})", "Sales Order(s)", string.IsNullOrWhiteSpace(data.OrderNumbers) ? "—" : data.OrderNumbers);
        AddDetailRow(group, "Transporter", EmptyDash(data.Transporter), "Vehicle No.", EmptyDash(data.VehicleNumber));
        AddDetailRow(group, "LR / Bilty No.", EmptyDash(data.LrNumber), "Total Quantity", data.TotalQuantity.ToString("0.###"));
        document.Blocks.Add(details);
        document.Blocks.Add(new Paragraph(new Run("DISPATCHED ITEMS"))
        {
            FontWeight = FontWeights.Bold, FontSize = 12, Margin = new Thickness(0, 18, 0, 8)
        });

        var table = new Table { CellSpacing = 0, BorderBrush = Brushes.Gray, BorderThickness = new Thickness(0.6) };
        table.Columns.Add(new TableColumn { Width = new GridLength(85) });
        table.Columns.Add(new TableColumn { Width = new GridLength(1, GridUnitType.Star) });
        table.Columns.Add(new TableColumn { Width = new GridLength(55) });
        table.Columns.Add(new TableColumn { Width = new GridLength(85) });
        var rows = new TableRowGroup();
        table.RowGroups.Add(rows);
        var header = new TableRow { Background = new SolidColorBrush(Color.FromRgb(23, 50, 77)), Foreground = Brushes.White, FontWeight = FontWeights.Bold };
        header.Cells.Add(Cell("Item Code"));
        header.Cells.Add(Cell("Description"));
        header.Cells.Add(Cell("Unit"));
        header.Cells.Add(Cell("Quantity", TextAlignment.Right));
        rows.Rows.Add(header);

        foreach (var line in data.Lines)
        {
            var row = new TableRow();
            row.Cells.Add(Cell(line.ItemCode));
            row.Cells.Add(Cell(line.ItemName));
            row.Cells.Add(Cell(line.Unit));
            row.Cells.Add(Cell(line.Quantity.ToString("0.###"), TextAlignment.Right));
            rows.Rows.Add(row);
        }
        document.Blocks.Add(table);

        if (!string.IsNullOrWhiteSpace(data.Notes))
            document.Blocks.Add(new Paragraph(new Run("Notes: " + data.Notes)) { Margin = new Thickness(0, 14, 0, 0) });

        var sign = new Paragraph(new Run("Received in good condition\n\nReceiver's Signature: ____________________"))
        {
            TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 48, 0, 0)
        };
        document.Blocks.Add(sign);
        document.Blocks.Add(new Paragraph(new Run("This is a system-generated dispatch challan."))
        {
            FontSize = 9, Foreground = Brushes.DimGray,
            TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 28, 0, 0)
        });
        return document;
    }

    private static void AddDetailRow(TableRowGroup group, string leftLabel, string leftValue, string rightLabel, string rightValue)
    {
        var row = new TableRow();
        row.Cells.Add(Cell($"{leftLabel}: {leftValue}"));
        row.Cells.Add(Cell($"{rightLabel}: {rightValue}"));
        group.Rows.Add(row);
    }

    private static TableCell Cell(string value, TextAlignment alignment = TextAlignment.Left)
        => new(new Paragraph(new Run(value)) { TextAlignment = alignment, Margin = new Thickness(5, 4, 5, 4) })
        { BorderBrush = Brushes.LightGray, BorderThickness = new Thickness(0.4) };

    private static string EmptyDash(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;

    private void Print_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() != true) return;
        var paginator = ((IDocumentPaginatorSource)_document).DocumentPaginator;
        paginator.PageSize = new Size(dialog.PrintableAreaWidth, dialog.PrintableAreaHeight);
        dialog.PrintDocument(paginator, "UnitFlow360 Dispatch Challan");
    }
}