using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Infrastructure.Technical;
using ErpSerramenti.Tests.Infrastructure;
using Xunit;

namespace ErpSerramenti.Tests.Application;

public sealed class HardwareSheetTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Parse_Template_ReadsAllFields()
    {
        var openingTypeIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["F1DK"] = 7 };
        var result = HardwareCsvParser.Parse(HardwareCsvParser.Template(), openingTypeIds);

        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Items.Count);

        var crem = result.Items.First(i => i.ArticleCode == "CREM-001");
        Assert.Equal(7, crem.OpeningTypeId);
        Assert.Equal(1, crem.SashIndex);
        Assert.Equal(HardwarePlacement.Handle, crem.Side);
        Assert.Equal(HardwarePlacement.Bottom, crem.Reference);
        Assert.Equal(0m, crem.PositionMm);
        Assert.Equal(800m, crem.Length1Mm);
        Assert.Equal(HardwareSeat.Sash, crem.Seat);
        Assert.Equal("FORO-MANIGLIA", crem.Machining);
        Assert.Equal(2, crem.ScrewHoles.Count);
        Assert.Contains(crem.ScrewHoles, h => h.XMm == 35m && h.ScrewType == "4x25");
        Assert.Contains(crem.ScrewHoles, h => h.XMm == 765m && h.ScrewType == "4x25");
        Assert.Equal(1000m, crem.HandleHeightMm);
        Assert.Equal(50m, crem.TrimSide1Mm);
        Assert.Equal(50m, crem.TrimSide2Mm);
        Assert.Equal(new decimal[] { 120m, 680m }, crem.LockingPinPositionsMm);
        Assert.Equal(18.50m, crem.Cost);

        var cern = result.Items.First(i => i.ArticleCode == "CERN-002");
        Assert.Null(cern.SashIndex);
        Assert.Equal(HardwarePlacement.Hinges, cern.Side);
        Assert.Equal(HardwarePlacement.Top, cern.Reference);
        Assert.Equal(150m, cern.PositionMm);
        Assert.Equal(HardwareSeat.Frame, cern.Seat);
        Assert.Equal(2, cern.Sequence);
        Assert.Equal(6.20m, cern.Cost);
    }

    [Fact]
    public void Parse_TabSeparatedWithAccentsAndThousands()
    {
        var openingTypeIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["F1DK"] = 7 };
        var text = "Tipologia\tCodice\tLato\tRiferimento\tPosizione\tSede\tRasabilità lato 1\tCosto\r\n" +
                   "f1dk\tX1\tdestra\tsotto\t1.234,5\ttelaio\t12,5\t3.5\r\n";
        var result = HardwareCsvParser.Parse(text, openingTypeIds);

        Assert.Empty(result.Errors);
        Assert.Single(result.Items);

        var item = result.Items[0];
        Assert.Equal(1234.5m, item.PositionMm);
        Assert.Equal(HardwarePlacement.Right, item.Side);
        Assert.Equal(HardwareSeat.Frame, item.Seat);
        Assert.Equal(12.5m, item.TrimSide1Mm);
        Assert.Equal(3.5m, item.Cost);
    }

    [Fact]
    public void Parse_UnknownOpening_ReportsError()
    {
        var openingTypeIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["F1DK"] = 7 };
        var text = "Tipologia;Anta;Codice;Lato;Riferimento;Posizione;Sede;Costo\r\n" +
                   "F9;;X1;Maniglia;Sotto;0;Anta;10,00\r\n";
        var result = HardwareCsvParser.Parse(text, openingTypeIds);

        Assert.Empty(result.Items);
        Assert.Contains(result.Errors, e => e.StartsWith("Riga 2:") && e.Contains("F9"));
        Assert.Contains("F9", result.UnknownOpeningNames);
    }

    [Fact]
    public void Parse_MissingRequiredColumn_ReportsIt()
    {
        var openingTypeIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["F1DK"] = 7 };
        var text = "Tipologia;Anta;Codice;Lato;Riferimento;Posizione;Costo\r\n" +
                   "F1DK;;X1;Maniglia;Sotto;0;10,00\r\n";
        var result = HardwareCsvParser.Parse(text, openingTypeIds);

        Assert.Empty(result.Items);
        Assert.Contains("Colonna mancante nel file: Sede.", result.Errors);
    }

    [Fact]
    public async Task Import_SavesItemsWithHolesAndPins()
    {
        var ct = CancellationToken.None;
        int openingTypeId;
        int sheetId;

        await using (var ctx = _db.CreateContext())
        {
            var openingTypeService = new OpeningTypeService(new OpeningTypeRepository(ctx));
            var openingType = await openingTypeService.CreateAsync(
                "1", "F1DK", OpeningKind.TiltTurn, 1, 400, 2000, 400, 2400, ct);
            openingTypeId = openingType.Id;

            var sheetService = new HardwareSheetService(
                new HardwareSheetRepository(ctx), new OpeningTypeRepository(ctx));
            var sheet = await sheetService.CreateAsync("WK1", "Winkhaus", null, ct);
            sheetId = sheet.Id;

            var result = await sheetService.ImportCsvAsync(sheet.Id, HardwareCsvParser.Template(), "/tmp/winkhaus.csv", ct);
            Assert.Empty(result.Errors);
        }

        await using (var ctx = _db.CreateContext())
        {
            var sheetService = new HardwareSheetService(
                new HardwareSheetRepository(ctx), new OpeningTypeRepository(ctx));
            var sheet = (await sheetService.GetAsync(sheetId, ct))!;

            Assert.Equal(2, sheet.Items.Count);
            Assert.Equal("winkhaus.csv", sheet.LastImportFileName);

            var crem = sheet.Items.First(i => i.ArticleCode == "CREM-001");
            Assert.Equal(2, crem.ScrewHoles.Count);
            Assert.Equal(new decimal[] { 120m, 680m }, crem.LockingPinPositionsMm);
            Assert.Equal(openingTypeId, crem.OpeningTypeId);
        }
    }

    [Fact]
    public async Task Import_WithErrors_KeepsPreviousItems()
    {
        var ct = CancellationToken.None;
        int sheetId;

        await using (var ctx = _db.CreateContext())
        {
            var openingTypeService = new OpeningTypeService(new OpeningTypeRepository(ctx));
            await openingTypeService.CreateAsync(
                "1", "F1DK", OpeningKind.TiltTurn, 1, 400, 2000, 400, 2400, ct);

            var sheetService = new HardwareSheetService(
                new HardwareSheetRepository(ctx), new OpeningTypeRepository(ctx));
            var sheet = await sheetService.CreateAsync("WK1", "Winkhaus", null, ct);
            sheetId = sheet.Id;

            var result = await sheetService.ImportCsvAsync(sheet.Id, HardwareCsvParser.Template(), "/tmp/winkhaus.csv", ct);
            Assert.Empty(result.Errors);
        }

        await using (var ctx = _db.CreateContext())
        {
            var sheetService = new HardwareSheetService(
                new HardwareSheetRepository(ctx), new OpeningTypeRepository(ctx));
            var badCsv = "Tipologia;Anta;Codice;Lato;Riferimento;Posizione;Sede;Costo\r\n" +
                         "F9;;X1;Maniglia;Sotto;0;Anta;10,00\r\n";
            var result = await sheetService.ImportCsvAsync(sheetId, badCsv, null, ct);
            Assert.NotEmpty(result.Errors);
        }

        await using (var ctx = _db.CreateContext())
        {
            var sheetService = new HardwareSheetService(
                new HardwareSheetRepository(ctx), new OpeningTypeRepository(ctx));
            var sheet = (await sheetService.GetAsync(sheetId, ct))!;
            Assert.Equal(2, sheet.Items.Count);
        }
    }
}
