using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UnitFlow360.Core.Entities;
using UnitFlow360.Infrastructure.Data;
using UnitFlow360.Infrastructure.Services;
using Xunit;

namespace UnitFlow360.Tests;

public sealed class ProductionExecutionWorkflowTests
{
    private sealed record Fixture(SqliteConnection Connection, DbContextOptions<UnitFlow360DbContext> Options,
        int RawItemId, string OrderNumber);

    private static Fixture CreateFixture()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<UnitFlow360DbContext>()
            .UseSqlite(connection).Options;
        using var db = new UnitFlow360DbContext(options);
        db.Database.EnsureCreated();

        var category = new ItemCategory { Name = "Production materials" };
        db.ItemCategories.Add(category);
        db.SaveChanges();

        var raw = new Item { Code = "RM-001", Name = "Raw component", CategoryId = category.Id, UnitOfMeasure = "Nos" };
        var finished = new Item { Code = "FG-001", Name = "Finished product", CategoryId = category.Id, UnitOfMeasure = "Nos" };
        db.Items.AddRange(raw, finished);
        db.SaveChanges();

        var bom = new BillOfMaterial
        {
            FinishedItemId = finished.Id,
            FinishedItemCodeSnapshot = finished.Code,
            FinishedItemNameSnapshot = finished.Name,
            RevisionCode = "A",
            Status = "Active",
            EffectiveFrom = new DateTime(2026, 1, 1)
        };
        bom.Lines.Add(new BillOfMaterialLine
        {
            ComponentItemId = raw.Id,
            ComponentItemCodeSnapshot = raw.Code,
            ComponentItemNameSnapshot = raw.Name,
            UnitOfMeasureSnapshot = raw.UnitOfMeasure,
            QuantityPer = 2m,
            ScrapPercent = 0m
        });
        db.BillOfMaterials.Add(bom);
        db.SaveChanges();

        const string orderNumber = "PROD-TEST-001";
        db.ProductionOrders.Add(new ProductionOrder
        {
            OrderNumber = orderNumber,
            FinishedItemId = finished.Id,
            BillOfMaterialId = bom.Id,
            FinishedItemCodeSnapshot = finished.Code,
            FinishedItemNameSnapshot = finished.Name,
            BomRevisionSnapshot = bom.RevisionCode,
            PlannedQuantity = 5m,
            PlannedStartDate = new DateTime(2026, 12, 1),
            Status = "Planned"
        });

        var opening = new StockMovement
        {
            DocumentNumber = "ST-2026-000001",
            MovementType = "Opening",
            MovementDate = new DateTime(2026, 12, 1),
            Reference = "Test opening stock"
        };
        opening.Lines.Add(new StockMovementLine
        {
            ItemId = raw.Id,
            ItemCodeSnapshot = raw.Code,
            ItemNameSnapshot = raw.Name,
            UnitOfMeasureSnapshot = raw.UnitOfMeasure,
            Quantity = 20m
        });
        db.StockMovements.Add(opening);
        db.SaveChanges();
        return new Fixture(connection, options, raw.Id, orderNumber);
    }

    private static ProductionExecutionService CreateService(Fixture fixture)
        => new(() => new UnitFlow360DbContext(fixture.Options));

    private static decimal GetRawOnHand(Fixture fixture)
    {
        using var db = new UnitFlow360DbContext(fixture.Options);
        var movements = db.StockMovementLines.AsNoTracking().Include(x => x.StockMovement)
            .Where(x => x.ItemId == fixture.RawItemId).ToList();
        return movements.Sum(x => x.StockMovement!.MovementType switch
        {
            "Opening" or "Receipt" or "Adjustment" => x.Quantity,
            "Issue" or "AdjustmentOut" => -x.Quantity,
            _ => 0m
        });
    }

    [Fact]
    public void Partial_material_return_reconciles_and_order_can_be_closed()
    {
        var fixture = CreateFixture();
        using var keepAlive = fixture.Connection;
        var service = CreateService(fixture);

        service.ReleaseOrder(fixture.OrderNumber);
        service.IssueMaterials(fixture.OrderNumber,
            new[] { new ProductionIssueInput(fixture.RawItemId, 10m) }, new DateTime(2026, 12, 2));
        service.ReceiveFinishedGoods(fixture.OrderNumber, 4m, new DateTime(2026, 12, 3));

        var returnNumber = service.ReturnUnusedMaterials(fixture.OrderNumber,
            new[] { new ProductionMaterialReturnInput(fixture.RawItemId, 2m) }, new DateTime(2026, 12, 4));

        Assert.StartsWith("MR-2026-", returnNumber);
        Assert.Equal(12m, GetRawOnHand(fixture));

        service.IssueMaterials(fixture.OrderNumber,
            new[] { new ProductionIssueInput(fixture.RawItemId, 2m) }, new DateTime(2026, 12, 5));
        service.ReceiveFinishedGoods(fixture.OrderNumber, 1m, new DateTime(2026, 12, 6));
        service.CloseOrder(fixture.OrderNumber, new DateTime(2026, 12, 7));

        using var db = new UnitFlow360DbContext(fixture.Options);
        var order = db.ProductionOrders.Single(x => x.OrderNumber == fixture.OrderNumber);
        Assert.Equal("Completed", order.Status);
        Assert.Contains("Controlled close-out", order.Notes);
        Assert.Contains(db.ProductionExecutionDocuments, x => x.DocumentType == "Material Return"
            && x.DocumentNumber == returnNumber);
    }

    [Fact]
    public void Material_return_cannot_exceed_net_issued_quantity_and_rolls_back()
    {
        var fixture = CreateFixture();
        using var keepAlive = fixture.Connection;
        var service = CreateService(fixture);
        service.ReleaseOrder(fixture.OrderNumber);
        service.IssueMaterials(fixture.OrderNumber,
            new[] { new ProductionIssueInput(fixture.RawItemId, 10m) }, new DateTime(2026, 12, 2));

        using var beforeDb = new UnitFlow360DbContext(fixture.Options);
        var movementCount = beforeDb.StockMovements.Count();
        Assert.Throws<InvalidOperationException>(() => service.ReturnUnusedMaterials(fixture.OrderNumber,
            new[] { new ProductionMaterialReturnInput(fixture.RawItemId, 10.001m) }, new DateTime(2026, 12, 3)));

        using var afterDb = new UnitFlow360DbContext(fixture.Options);
        Assert.Equal(movementCount, afterDb.StockMovements.Count());
        Assert.Equal(10m, GetRawOnHand(fixture));
    }

    [Fact]
    public void Material_return_cannot_undercut_material_support_for_finished_goods_already_received()
    {
        var fixture = CreateFixture();
        using var keepAlive = fixture.Connection;
        var service = CreateService(fixture);
        service.ReleaseOrder(fixture.OrderNumber);
        service.IssueMaterials(fixture.OrderNumber,
            new[] { new ProductionIssueInput(fixture.RawItemId, 10m) }, new DateTime(2026, 12, 2));
        service.ReceiveFinishedGoods(fixture.OrderNumber, 5m, new DateTime(2026, 12, 3));

        Assert.Throws<InvalidOperationException>(() => service.ReturnUnusedMaterials(fixture.OrderNumber,
            new[] { new ProductionMaterialReturnInput(fixture.RawItemId, 2m) }, new DateTime(2026, 12, 4)));
        Assert.Equal(10m, GetRawOnHand(fixture));
    }

    [Fact]
    public void Production_order_cannot_close_before_full_planned_output_is_received()
    {
        var fixture = CreateFixture();
        using var keepAlive = fixture.Connection;
        var service = CreateService(fixture);
        service.ReleaseOrder(fixture.OrderNumber);
        service.IssueMaterials(fixture.OrderNumber,
            new[] { new ProductionIssueInput(fixture.RawItemId, 10m) }, new DateTime(2026, 12, 2));
        service.ReceiveFinishedGoods(fixture.OrderNumber, 4m, new DateTime(2026, 12, 3));

        Assert.Throws<InvalidOperationException>(() =>
            service.CloseOrder(fixture.OrderNumber, new DateTime(2026, 12, 4)));
        using var db = new UnitFlow360DbContext(fixture.Options);
        Assert.Equal("InProgress", db.ProductionOrders.Single().Status);
    }
}
