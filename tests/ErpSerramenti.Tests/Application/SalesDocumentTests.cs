using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Infrastructure.Profiles;
using ErpSerramenti.Infrastructure.Sales;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public sealed class SalesDocumentTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();
    private readonly CancellationToken ct = CancellationToken.None;

    public void Dispose() => _db.Dispose();

    // ── Domain tests (no database) ──────────────────────────────────────

    [Fact]
    public void Totals()
    {
        var doc = new SalesDocument(
            SalesDocumentKind.Quote, 2026, 1, new DateOnly(2026, 3, 1), 1, 1);

        var line1 = doc.AddLine("Finestra", 2, null, 500m, 300m);
        doc.AddLine("Posa", 1, null, 150m, 100m);

        doc.UpdateLine(line1.Id, "Finestra", 2, null, 10m);

        doc.Update(
            date: new DateOnly(2026, 3, 1),
            customerId: 1,
            priceListId: 1,
            reference: null,
            notes: null,
            discountPercent: 5m,
            vatRate: 22m);

        Assert.Equal(1050m, doc.LinesTotal);
        Assert.Equal(52.50m, doc.DiscountAmount);
        Assert.Equal(997.50m, doc.Taxable);
        Assert.Equal(219.45m, doc.VatAmount);
        Assert.Equal(1216.95m, doc.Total);
        Assert.Equal(700m, doc.TotalCost);
        Assert.Equal(297.50m, doc.Margin);
        Assert.Equal(29.82m, doc.MarginPercent);
        Assert.Equal("P2026/0001", doc.DisplayNumber);
    }

    [Fact]
    public async Task Lines_RemoveAndMove()
    {
        var (customerId, priceListId) = await SeedAsync(ct);
        using var ctx = _db.CreateContext();
        var doc = new SalesDocument(
            SalesDocumentKind.Quote, 2026, 1, new DateOnly(2026, 3, 1), customerId, priceListId);
        ctx.Add(doc);

        var a = doc.AddLine("A", 1, null, 100m, 50m);
        var b = doc.AddLine("B", 1, null, 100m, 50m);
        var c = doc.AddLine("C", 1, null, 100m, 50m);
        await ctx.SaveChangesAsync(ct);

        doc.MoveLine(c.Id, -1);

        var lines = doc.Lines.ToList();
        Assert.Equal(["A", "C", "B"], lines.Select(l => l.Description));
        Assert.Equal([1, 2, 3], lines.Select(l => l.Sequence));

        doc.RemoveLine(a.Id);

        lines = doc.Lines.ToList();
        Assert.Equal(["C", "B"], lines.Select(l => l.Description));
        Assert.Equal([1, 2], lines.Select(l => l.Sequence));
    }

    [Fact]
    public void States()
    {
        var doc = new SalesDocument(
            SalesDocumentKind.Quote, 2026, 1, new DateOnly(2026, 3, 1), 1, 1);

        Assert.Throws<DomainException>(() => doc.Issue());

        doc.AddLine("Finestra", 1, null, 500m, 300m);
        doc.Issue();
        Assert.Equal(SalesDocumentStatus.Issued, doc.Status);

        Assert.Throws<DomainException>(() =>
            doc.Update(new DateOnly(2026, 3, 1), 1, 1, null, null, 0m, 22m));

        doc.Accept();
        Assert.Equal(SalesDocumentStatus.Accepted, doc.Status);

        var order = SalesDocument.CreateOrderFrom(doc, 2026, 1, new DateOnly(2026, 4, 1));
        Assert.Equal(SalesDocumentKind.Order, order.Kind);
        Assert.Equal(SalesDocumentStatus.Draft, order.Status);
        Assert.Single(order.Lines);
        Assert.Equal(doc.LinesTotal, order.LinesTotal);
        Assert.Equal("O2026/0001", order.DisplayNumber);

        var draft = new SalesDocument(
            SalesDocumentKind.Quote, 2026, 2, new DateOnly(2026, 3, 1), 1, 1);
        draft.AddLine("X", 1, null, 100m, 50m);
        Assert.Throws<DomainException>(() =>
            SalesDocument.CreateOrderFrom(draft, 2026, 1, new DateOnly(2026, 4, 1)));
    }

    // ── SQLite integration tests ────────────────────────────────────────

    private async Task<(int customerId, int priceListId)> SeedAsync(CancellationToken ct)
    {
        using var ctx = _db.CreateContext();
        var partyService = new PartyService(new PartyRepository(ctx));

        var client = await partyService.CreateAsync(new PartyInput(
            Code: "CLI1",
            Name: "Client Co",
            IsCustomer: true,
            IsSupplier: false,
            IsSystemManufacturer: false,
            VatNumber: "09876543210",
            TaxCode: null,
            SdiCode: null,
            Email: null,
            Pec: null,
            Phone: null,
            PaymentTermId: null,
            Notes: null), ct);

        var priceListService = new PriceListService(new PriceListRepository(ctx));
        var priceList = await priceListService.CreateAsync(
            "L1", "Listino", new DateOnly(2026, 1, 1), null, ct);

        return (client.Id, priceList.Id);
    }

    private SalesDocumentService CreateService(ErpSerramenti.Infrastructure.Persistence.ErpDbContext ctx)
    {
        var pricing = new PositionPricingService(
            new PriceListRepository(ctx),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.GlassRepository(ctx));

        var calculation = new PositionCalculationService(
            new OpeningTypeRepository(ctx),
            new OpeningRepository(ctx),
            new ProfileRepository(ctx),
            new HardwareSheetService(new HardwareSheetRepository(ctx), new OpeningRepository(ctx)),
            new CostRuleService(new CostRuleRepository(ctx)),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ArticleRepository(ctx));

        return new SalesDocumentService(
            new SalesDocumentRepository(ctx),
            pricing,
            calculation,
            new FixedClock());
    }

    [Fact]
    public async Task Service_NumberingAndPersistence()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        int q1Id;
        using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx);

            var q1 = await service.CreateAsync(
                SalesDocumentKind.Quote,
                customerId,
                priceListId,
                new DateOnly(2026, 4, 1), ct);
            Assert.Equal(1, q1.Number);

            var q2 = await service.CreateAsync(
                SalesDocumentKind.Quote,
                customerId,
                priceListId,
                new DateOnly(2026, 4, 1), ct);
            Assert.Equal(2, q2.Number);

            await service.AddFreeLineAsync(q1.Id, "Finestra", 2, 500m, 300m, ct);
            q1Id = q1.Id;
        }

        using (var ctx = _db.CreateContext())
        {
            var repo = new SalesDocumentRepository(ctx);
            var doc = await repo.GetAsync(q1Id, ct);
            Assert.NotNull(doc);
            Assert.Single(doc!.Lines);
            Assert.Equal(1220m, doc.Total);
        }
    }

    [Fact]
    public async Task Service_ConfigurationRoundTrip()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        int docId;
        using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx);
            var doc = await service.CreateAsync(
                SalesDocumentKind.Quote,
                customerId,
                priceListId,
                new DateOnly(2026, 4, 1), ct);

            var config = new PositionConfiguration
            {
                OpeningTypeId = 1,
                SystemId = 2,
                WidthMm = 1200,
                HeightMm = 1400,
                FrameProfileId = 3,
                SashProfileId = 4,
                GlazingBeadProfileId = 5,
                MullionProfileId = null,
                GlassId = 6,
                FinishId = null,
                OptionValueIds = [7, 8],
                AccessoryIds = [9],
            };

            doc.AddLine("Config", 1, config, 500m, 300m);
            await ctx.SaveChangesAsync(ct);
            docId = doc.Id;
        }

        using (var ctx = _db.CreateContext())
        {
            var repo = new SalesDocumentRepository(ctx);
            var doc = await repo.GetAsync(docId, ct);
            Assert.NotNull(doc);

            var line = Assert.Single(doc!.Lines);
            Assert.NotNull(line.Configuration);
            Assert.Equal(1200, line.Configuration!.WidthMm);
            Assert.Equal([7, 8], line.Configuration.OptionValueIds);
            Assert.Equal([9], line.Configuration.AccessoryIds);
        }
    }

    [Fact]
    public async Task Service_CreateOrderFromQuote()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        int quoteId;
        using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx);
            var quote = await service.CreateAsync(
                SalesDocumentKind.Quote,
                customerId,
                priceListId,
                new DateOnly(2026, 4, 1), ct);

            await service.AddFreeLineAsync(quote.Id, "Finestra", 1, 500m, 300m, ct);
            await service.IssueAsync(quote.Id, ct);
            await service.AcceptAsync(quote.Id, ct);

            quoteId = quote.Id;
        }

        using (var ctx = _db.CreateContext())
        {
            var service = CreateService(ctx);
            var order = await service.CreateOrderFromQuoteAsync(quoteId, ct);

            Assert.Equal(1, order.Number);
            Assert.Equal(new DateOnly(2026, 4, 1), order.Date);
            Assert.Equal(quoteId, order.SourceDocumentId);
            Assert.Single(order.Lines);
        }
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset Now => new(2026, 4, 1, 10, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public async Task Cutting_OnlyOrdersGoToProduction()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        using var ctx = _db.CreateContext();
        var service = CreateService(ctx);
        var quote = await service.CreateAsync(SalesDocumentKind.Quote, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        var order = await service.CreateAsync(SalesDocumentKind.Order, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        await service.AddFreeLineAsync(order.Id, "Posa", 1, 100m, 50m, ct);

        var cutting = new ErpSerramenti.Application.Production.CuttingReportService(
            new SalesDocumentRepository(ctx),
            new PartyRepository(ctx),
            new ErpSerramenti.Infrastructure.Organization.CompanyProfileReader(ctx),
            new ProfileRepository(ctx),
            new PositionCalculationService(
                new OpeningTypeRepository(ctx),
                new OpeningRepository(ctx),
                new ProfileRepository(ctx),
                new HardwareSheetService(new HardwareSheetRepository(ctx), new OpeningRepository(ctx)),
                new CostRuleService(new CostRuleRepository(ctx)),
                new FinishRepository(ctx),
                new AccessoryRepository(ctx),
                new ArticleRepository(ctx)));
        var settings = new ErpSerramenti.Calc.Cutting.CuttingSettings();

        await Assert.ThrowsAsync<DomainException>(() => cutting.BuildAsync(quote.Id, settings, ct));

        var report = await cutting.BuildAsync(order.Id, settings, ct);
        Assert.Empty(report.Profiles);
        Assert.Contains(report.Warnings, w => w.Contains("non ha posizioni"));
    }

    [Fact]
    public async Task AccessoryReport_OnlyOrders_AndNoAccessoriesExplains()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        using var ctx = _db.CreateContext();
        var service = CreateService(ctx);
        var quote = await service.CreateAsync(SalesDocumentKind.Quote, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        var order = await service.CreateAsync(SalesDocumentKind.Order, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        await service.AddFreeLineAsync(order.Id, "Posa", 1, 100m, 50m, ct);

        var report = new ErpSerramenti.Application.Production.AccessoryReportService(
            new SalesDocumentRepository(ctx),
            new PartyRepository(ctx),
            new ErpSerramenti.Infrastructure.Organization.CompanyProfileReader(ctx),
            new AccessoryRepository(ctx),
            new OpeningTypeRepository(ctx));

        var exQuote = await Assert.ThrowsAsync<DomainException>(() => report.BuildAsync(quote.Id, ct));
        Assert.Contains("Solo gli ordini", exQuote.Message);

        var ex = await Assert.ThrowsAsync<DomainException>(() => report.BuildAsync(order.Id, ct));
        Assert.Contains("non ha accessori", ex.Message);
    }

    [Fact]
    public async Task Service_DraftQuoteBecomesOrder_OnlyOnce()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        using var ctx = _db.CreateContext();
        var service = CreateService(ctx);
        var quote = await service.CreateAsync(SalesDocumentKind.Quote, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        await service.AddFreeLineAsync(quote.Id, "Finestra", 2, 500m, 300m, ct);

        var order = await service.CreateOrderFromQuoteAsync(quote.Id, ct);

        Assert.Equal(SalesDocumentKind.Order, order.Kind);
        Assert.Equal(SalesDocumentStatus.Accepted, quote.Status);
        Assert.Equal(2, order.Lines[0].Quantity);

        var ex = await Assert.ThrowsAsync<DomainException>(() => service.CreateOrderFromQuoteAsync(quote.Id, ct));
        Assert.Contains(order.DisplayNumber, ex.Message);
    }

    [Fact]
    public async Task Service_LockedQuote_ExplainsHowToEdit()
    {
        var (customerId, priceListId) = await SeedAsync(ct);

        using var ctx = _db.CreateContext();
        var service = CreateService(ctx);
        var quote = await service.CreateAsync(SalesDocumentKind.Quote, customerId, priceListId, new DateOnly(2026, 4, 1), ct);
        await service.AddFreeLineAsync(quote.Id, "Finestra", 1, 500m, 300m, ct);
        await service.IssueAsync(quote.Id, ct);

        // Emesso: il messaggio dice di premere Riapri
        var ex = await Assert.ThrowsAsync<DomainException>(() => service.AddFreeLineAsync(quote.Id, "Altra", 1, 1m, 1m, ct));
        Assert.Contains("Riapri", ex.Message);

        // Accettato ma senza ordine: si può riaprire
        await service.AcceptAsync(quote.Id, ct);
        await service.ReopenAsync(quote.Id, ct);
        Assert.Equal(SalesDocumentStatus.Draft, quote.Status);

        // Diventato ordine: non si riapre, le modifiche vanno sull'ordine
        var order = await service.CreateOrderFromQuoteAsync(quote.Id, ct);
        var ex2 = await Assert.ThrowsAsync<DomainException>(() => service.ReopenAsync(quote.Id, ct));
        Assert.Contains(order.DisplayNumber, ex2.Message);
    }
}
