using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Infrastructure.Profiles;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public sealed class PositionCalculationServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private sealed record Seed(
        int SystemId,
        int FrameProfileId,
        int SashProfileId,
        int BeadProfileId,
        int GlassId,
        int OpeningTypeId);

    private async Task<Seed> SeedAsync()
    {
        var ct = CancellationToken.None;

        using var ctx = _db.CreateContext();

        // Manufacturer
        var partyRepo = new PartyRepository(ctx);
        var partyService = new PartyService(partyRepo);
        var manufacturer = await partyService.CreateAsync(new PartyInput(
            Code: "MFG1",
            Name: "Manufacturer Co",
            IsCustomer: false,
            IsSupplier: false,
            IsSystemManufacturer: true,
            VatNumber: "12345678901",
            TaxCode: null,
            SdiCode: null,
            Email: null,
            Pec: null,
            Phone: null,
            PaymentTermId: null,
            Notes: null), ct);

        // Profile system
        var systemService = new ProfileSystemService(
            new ProfileSystemRepository(ctx),
            partyRepo);
        var system = await systemService.CreateAsync(
            manufacturer.Id, "Sistema 70", ProfileMaterial.Aluminium, null, ct);

        // Profiles
        var profileService = new ProfileService(
            new ProfileRepository(ctx),
            new ProfileSystemRepository(ctx),
            new AcadSectionImporter());

        var frame = await profileService.CreateAsync(system.Id, new ProfileInput(
            Code: "T60",
            Description: "Telaio T60",
            Role: ProfileRole.Frame,
            Dimensions: new ProfileDimensions(60, 70, 0, 20, 0, 0),
            WeightKgPerMeter: 1.5m,
            BarLengthMm: 6500,
            WeldAllowanceMm: 3m), ct);

        var sash = await profileService.CreateAsync(system.Id, new ProfileInput(
            Code: "A80",
            Description: "Anta A80",
            Role: ProfileRole.Sash,
            Dimensions: new ProfileDimensions(80, 70, 8, 20, 22, 2),
            WeightKgPerMeter: 1.8m,
            BarLengthMm: 6500,
            WeldAllowanceMm: 3m), ct);

        var bead = await profileService.CreateAsync(system.Id, new ProfileInput(
            Code: "F20",
            Description: "Fermavetro F20",
            Role: ProfileRole.GlazingBead,
            Dimensions: new ProfileDimensions(20, 20, 0, 0, 0, 0),
            WeightKgPerMeter: 0.3m,
            BarLengthMm: 6500,
            WeldAllowanceMm: 0m), ct);

        // Glass
        var glassService = new GlassService(new GlassRepository(ctx));
        var glass = await glassService.CreateAsync(new GlassInput(
            "4-16-4", "Vetrocamera", 24, null, true, 1.1m, null, null, null), ct);

        // Cost rules
        var costRuleService = new CostRuleService(new CostRuleRepository(ctx));
        var effectiveDate = new DateOnly(2026, 1, 1);

        await costRuleService.AddProfileCostAsync(frame.Id, CostUnit.PerMeter, 10m, effectiveDate, null, ct);
        await costRuleService.AddProfileCostAsync(sash.Id, CostUnit.PerMeter, 12m, effectiveDate, null, ct);
        await costRuleService.AddProfileCostAsync(bead.Id, CostUnit.PerMeter, 2m, effectiveDate, null, ct);
        await costRuleService.AddGlassCostAsync(glass.Id, 40m, 0.5m, effectiveDate, null, ct);

        // Opening type
        var openingTypeService = TestOpenings.Service(ctx);
        var openingType = await openingTypeService.CreateWithSashesAsync(
            "AR1", "Anta ribalta 1 anta",
            1, 400, 2000, 400, 2400, ct);

        return new Seed(
            system.Id,
            frame.Id,
            sash.Id,
            bead.Id,
            glass.Id,
            openingType.Id);
    }

    private PositionCalculationService CreateService()
    {
        var ctx = _db.CreateContext();
        return new PositionCalculationService(
            new OpeningTypeRepository(ctx),
            new OpeningRepository(ctx),
            new ProfileRepository(ctx),
            new HardwareSheetService(new HardwareSheetRepository(ctx), new OpeningRepository(ctx)),
            new CostRuleService(new CostRuleRepository(ctx)),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ArticleRepository(ctx));
    }

    [Fact]
    public async Task Calculate_OneSash_ReturnsBomCostsAndHardwareWarning()
    {
        var seed = await SeedAsync();
        var service = CreateService();

        var request = new PositionRequest(
            OpeningTypeId: seed.OpeningTypeId,
            SystemId: seed.SystemId,
            WidthMm: 1000,
            HeightMm: 1400,
            FrameProfileId: seed.FrameProfileId,
            SashProfileId: seed.SashProfileId,
            GlazingBeadProfileId: seed.BeadProfileId,
            MullionProfileId: null,
            GlassId: seed.GlassId,
            FinishId: null,
            SelectedOptionValueIds: [],
            AccessoryIds: [],
            Date: new DateOnly(2026, 6, 1));

        var result = await service.CalculateAsync(request, CancellationToken.None);

        Assert.NotEmpty(result.Bom.Cuts);
        Assert.Single(result.Bom.Sashes);
        Assert.NotEmpty(result.CostLines);
        Assert.Equal(result.CostLines.Sum(l => l.Total), result.MaterialCost);
        Assert.True(result.MaterialCost > 0m);
        Assert.Empty(result.Hardware);
        Assert.Contains(result.Warnings,
            w => w.Contains("ferramenta", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Calculate_SizeOutOfRange_Throws()
    {
        var seed = await SeedAsync();
        var service = CreateService();

        var request = new PositionRequest(
            OpeningTypeId: seed.OpeningTypeId,
            SystemId: seed.SystemId,
            WidthMm: 300,
            HeightMm: 1400,
            FrameProfileId: seed.FrameProfileId,
            SashProfileId: seed.SashProfileId,
            GlazingBeadProfileId: seed.BeadProfileId,
            MullionProfileId: null,
            GlassId: seed.GlassId,
            FinishId: null,
            SelectedOptionValueIds: [],
            AccessoryIds: [],
            Date: new DateOnly(2026, 6, 1));

        await Assert.ThrowsAsync<DomainException>(
            () => service.CalculateAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task Calculate_MissingCost_AddsWarning()
    {
        var seed = await SeedAsync();
        var service = CreateService();

        var request = new PositionRequest(
            OpeningTypeId: seed.OpeningTypeId,
            SystemId: seed.SystemId,
            WidthMm: 1000,
            HeightMm: 1400,
            FrameProfileId: seed.FrameProfileId,
            SashProfileId: seed.SashProfileId,
            GlazingBeadProfileId: seed.BeadProfileId,
            MullionProfileId: null,
            GlassId: seed.GlassId,
            FinishId: null,
            SelectedOptionValueIds: [],
            AccessoryIds: [],
            Date: new DateOnly(2025, 6, 1));

        var result = await service.CalculateAsync(request, CancellationToken.None);

        Assert.Contains(result.Warnings, w => w.StartsWith("Costo mancante"));
    }

[Fact]
public async Task Calculate_WithHardwareSheet_AddsHardwareCost()
{
    var seed = await SeedAsync();
    var ct = CancellationToken.None;

    await using (var ctx = _db.CreateContext())
    {
        var sheetService = new HardwareSheetService(
            new HardwareSheetRepository(ctx), new OpeningRepository(ctx));
        var sheet = await sheetService.CreateAsync("WK1", "Winkhaus", null, ct);

        var csv = "Apertura;Anta;Codice;Lato;Riferimento;Posizione;Sede;Costo\r\n" +
                  "DK destra;1;CREM;Maniglia;Sotto;0;Anta;18,50\r\n" +
                  "DK destra;;CERN;Cerniere;Sopra;150;Telaio;6,20\r\n";
        var result = await sheetService.ImportCsvAsync(sheet.Id, csv, null, ct);
        Assert.Empty(result.Errors);
    }

    var service = CreateService();
    var request = new PositionRequest(
        OpeningTypeId: seed.OpeningTypeId,
        SystemId: seed.SystemId,
        WidthMm: 1000,
        HeightMm: 1400,
        FrameProfileId: seed.FrameProfileId,
        SashProfileId: seed.SashProfileId,
        GlazingBeadProfileId: seed.BeadProfileId,
        MullionProfileId: null,
        GlassId: seed.GlassId,
        FinishId: null,
        SelectedOptionValueIds: [],
        AccessoryIds: [],
        Date: new DateOnly(2026, 6, 1));

    var calcResult = await service.CalculateAsync(request, ct);

    var hardwareLines = calcResult.CostLines.Where(l => l.Kind == "Ferramenta").ToList();
    Assert.Equal(2, hardwareLines.Count);
    Assert.Equal(24.70m, hardwareLines.Sum(l => l.Total));
    Assert.DoesNotContain(calcResult.Warnings,
        w => w.Contains("Ferramenta non calcolata", StringComparison.OrdinalIgnoreCase));
}

[Fact]
public async Task Calculate_WithHandleHeight_KeepsOnlyMatchingArticles()
{
    var seed = await SeedAsync();
    var ct = CancellationToken.None;

    await using (var ctx = _db.CreateContext())
    {
        var sheetService = new HardwareSheetService(
            new HardwareSheetRepository(ctx), new OpeningRepository(ctx));
        var sheet = await sheetService.CreateAsync("WK1", "Winkhaus", null, ct);

        var csv = "Apertura;Anta;Codice;Lato;Riferimento;Posizione;Sede;AltezzaManiglia;Costo\r\n" +
                  "DK destra;1;CREM-A;Maniglia;Sotto;0;Anta;500;18,50\r\n" +
                  "DK destra;1;CREM-B;Maniglia;Sotto;0;Anta;700;20,00\r\n" +
                  "DK destra;;CERN;Cerniere;Sopra;150;Telaio;;6,20\r\n";
        var result = await sheetService.ImportCsvAsync(sheet.Id, csv, null, ct);
        Assert.Empty(result.Errors);
    }

    var service = CreateService();
    var request = new PositionRequest(
        OpeningTypeId: seed.OpeningTypeId,
        SystemId: seed.SystemId,
        WidthMm: 1000,
        HeightMm: 1400,
        FrameProfileId: seed.FrameProfileId,
        SashProfileId: seed.SashProfileId,
        GlazingBeadProfileId: seed.BeadProfileId,
        MullionProfileId: null,
        GlassId: seed.GlassId,
        FinishId: null,
        SelectedOptionValueIds: [],
        AccessoryIds: [],
        Date: new DateOnly(2026, 6, 1),
        HandleHeightMm: 700m);

    var calcResult = await service.CalculateAsync(request, ct);

    var hardwareLines = calcResult.CostLines.Where(l => l.Kind == "Ferramenta").ToList();
    Assert.Equal(2, hardwareLines.Count);
    Assert.Equal(26.20m, hardwareLines.Sum(l => l.Total));
    Assert.DoesNotContain(calcResult.Warnings,
        w => w.Contains("Ferramenta non calcolata", StringComparison.OrdinalIgnoreCase));
}

        [Fact]
        public async Task Calculate_AccessoryWithOwnCost_AddsCostPerMeter()
        {
            var seed = await SeedAsync();
            var service = CreateService();

            int accId;
            using (var ctx = _db.CreateContext())
            {
                var acc = new Accessory("DAV", "Davanzale", AccessoryCategory.Sill);
                acc.SetQuantity(QuantityMode.WidthMeters, 1m);
                acc.SetDimensions(AccessoryDimensionSource.WindowWidth, 40m, AccessoryDimensionSource.Fixed, 50m, 250m);
                acc.SetCost(CostUnit.PerMeter, 30m);
                ctx.Set<ErpSerramenti.Domain.Technical.Accessory>().Add(acc);
                await ctx.SaveChangesAsync();
                accId = acc.Id;
            }

            var request = new PositionRequest(
                OpeningTypeId: seed.OpeningTypeId,
                SystemId: seed.SystemId,
                WidthMm: 1000,
                HeightMm: 1400,
                FrameProfileId: seed.FrameProfileId,
                SashProfileId: seed.SashProfileId,
                GlazingBeadProfileId: seed.BeadProfileId,
                MullionProfileId: null,
                GlassId: seed.GlassId,
                FinishId: null,
                SelectedOptionValueIds: [],
                AccessoryIds: [accId],
                Date: new DateOnly(2026, 6, 1));

            var result = await service.CalculateAsync(request, CancellationToken.None);

            var line = Assert.Single(result.CostLines, l => l.Kind == "Accessorio");
            var expectedQuantity = (1000 + 40) / 1000m;
            Assert.Equal(expectedQuantity, line.Quantity);
            Assert.Equal(30m, line.UnitAmount);
            Assert.Equal(CostUnit.PerMeter, line.Unit);
            Assert.Equal(Math.Round(expectedQuantity * 30m, 2), line.Total);
        }

    [Fact]
    public async Task Calculate_WithCostSettings_AddsLaborAndOverhead()
    {
        var seed = await SeedAsync();

        var settingsCtx = _db.CreateContext();
        await new CostSettingsService(new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(settingsCtx))
            .SaveAsync(new CostSettingsInput(30m, 60m, 15m, 0m, 10m, 0m), CancellationToken.None);

        var ctx = _db.CreateContext();
        var service = new PositionCalculationService(
            new OpeningTypeRepository(ctx),
            new OpeningRepository(ctx),
            new ProfileRepository(ctx),
            new HardwareSheetService(new HardwareSheetRepository(ctx), new OpeningRepository(ctx)),
            new CostRuleService(new CostRuleRepository(ctx)),
            new FinishRepository(ctx),
            new AccessoryRepository(ctx),
            new ArticleRepository(ctx),
            new ErpSerramenti.Infrastructure.Catalog.CostSettingsRepository(ctx));

        var request = new PositionRequest(
            OpeningTypeId: seed.OpeningTypeId,
            SystemId: seed.SystemId,
            WidthMm: 1000,
            HeightMm: 1400,
            FrameProfileId: seed.FrameProfileId,
            SashProfileId: seed.SashProfileId,
            GlazingBeadProfileId: seed.BeadProfileId,
            MullionProfileId: null,
            GlassId: seed.GlassId,
            FinishId: null,
            SelectedOptionValueIds: [],
            AccessoryIds: [],
            Date: new DateOnly(2026, 6, 1));

        var result = await service.CalculateAsync(request, CancellationToken.None);

        var labor = Assert.Single(result.CostLines, l => l.Kind == "Manodopera");
        Assert.Equal(1.25m, labor.Quantity);
        Assert.Equal(37.50m, labor.Total);

        var overhead = Assert.Single(result.CostLines, l => l.Kind == "Spese generali");
        var baseForOverhead = result.CostLines
            .Where(l => l.Kind != "Manodopera" && l.Kind != "Spese generali")
            .Sum(l => l.Total) + 37.50m;
        Assert.Equal(Math.Round(baseForOverhead * 0.10m, 2, MidpointRounding.AwayFromZero), overhead.Total);
        Assert.Equal(result.CostLines.Sum(l => l.Total), result.MaterialCost);
    }
}
