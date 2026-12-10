using ErpSerramenti.Infrastructure.Printing;
using System.Text;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Infrastructure.Sales;
using Xunit;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Test per il renderer PDF dei documenti di vendita.
/// </summary>
public sealed class SalesDocumentPdfTests
{
    /// <summary>
    /// Verifica che il renderer produca un PDF valido con costi e profilo aziendale.
    /// </summary>
    [Fact]
    public void Render_ProducesPdf()
    {
        var party = new Party("C001", "Mario Rossi Srl", true, false, false);
        var doc = new SalesDocument(SalesDocumentKind.Quote, 2026, 7, new DateOnly(2026, 5, 4), 1, 1);
        doc.AddLine("Finestra due ante", 2, null, 640.50m, 410m);
        doc.AddLine("Posa in opera", 1, null, 180m, 120m);
        var company = new CompanyProfile("Serramenti Demo Srl") { City = "Padova" };

        var renderer = new MigraDocSalesDocumentRenderer();
        var bytes = renderer.Render(
            new SalesDocumentPrintData(doc, party, company),
            true);

        Assert.True(bytes.Length > 1000);
        var header = Encoding.ASCII.GetString(bytes, 0, 4);
        Assert.Equal("%PDF", header);
    }

    /// <summary>
    /// Verifica che il renderer produca un PDF valido senza costi e senza profilo aziendale.
    /// </summary>
    [Fact]
    public void Render_ProducesPdf_WithoutCostsAndCompany()
    {
        var party = new Party("C001", "Mario Rossi Srl", true, false, false);
        var doc = new SalesDocument(SalesDocumentKind.Quote, 2026, 7, new DateOnly(2026, 5, 4), 1, 1);
        doc.AddLine("Finestra due ante", 2, null, 640.50m, 410m);
        doc.AddLine("Posa in opera", 1, null, 180m, 120m);

        var renderer = new MigraDocSalesDocumentRenderer();
        var bytes = renderer.Render(
            new SalesDocumentPrintData(doc, party, null),
            false);

        Assert.True(bytes.Length > 1000);
        var header = Encoding.ASCII.GetString(bytes, 0, 4);
        Assert.Equal("%PDF", header);
    }

    [Fact]
    public void Render_WithPositionDetails_AddsDrawingAndMaterials()
    {
        var party = new Party("C001", "Mario Rossi Srl", true, false, false);
        var doc = new SalesDocument(SalesDocumentKind.Quote, 2026, 7, new DateOnly(2026, 5, 4), 1, 1);
        doc.AddLine("Finestra due ante", 2, null, 640.50m, 410m);
        var line = doc.Lines[0];

        var openings = new Dictionary<int, ErpSerramenti.Calc.Bom.SashOpeningInfo>
        {
            [1] = new("DK destra", ErpSerramenti.Domain.Technical.OpeningMovement.TiltTurn, true,
                ErpSerramenti.Domain.Technical.SashSide.Left, ErpSerramenti.Domain.Technical.SashSide.Right),
            [2] = new("Battente", ErpSerramenti.Domain.Technical.OpeningMovement.Casement, false, null,
                ErpSerramenti.Domain.Technical.SashSide.Left),
        };
        var geometry = new ErpSerramenti.Calc.Bom.WindowLayoutCalculator().Compute(
            ErpSerramenti.Domain.Technical.FrameZone.Leaf(2, 1), 1200m, 1400m,
            new ErpSerramenti.Calc.Bom.GeometryDimensions(60, 80, 8, 10), openings, false);
        var detail = new PositionPrintDetail(
            line.Id, geometry, 75m, 1000m,
            [new PrintDetailRow("Misure", "1200 × 1400 mm")],
            [new PrintMaterialRow("Profilo", "T70", "Telaio", "2 pz", "taglio 1200 mm (45°/45°)")],
            123.45m);

        var withDetails = new MigraDocSalesDocumentRenderer().Render(
            new SalesDocumentPrintData(doc, party, null, new Dictionary<int, PositionPrintDetail> { [line.Id] = detail }),
            true);
        var withoutDetails = new MigraDocSalesDocumentRenderer().Render(
            new SalesDocumentPrintData(doc, party, null),
            true);

        Assert.Equal("%PDF", Encoding.ASCII.GetString(withDetails, 0, 4));
        // Il disegno (PNG incorporato) rende il PDF molto più grande
        Assert.True(withDetails.Length > withoutDetails.Length + 5000);
    }

    [Fact]
    public void WindowPng_ProducesPng()
    {
        var openings = new Dictionary<int, ErpSerramenti.Calc.Bom.SashOpeningInfo>
        {
            [1] = new("DK destra", ErpSerramenti.Domain.Technical.OpeningMovement.TiltTurn, true,
                ErpSerramenti.Domain.Technical.SashSide.Left, ErpSerramenti.Domain.Technical.SashSide.Right),
        };
        var geometry = new ErpSerramenti.Calc.Bom.WindowLayoutCalculator().Compute(
            ErpSerramenti.Domain.Technical.FrameZone.Leaf(1), 800m, 1400m,
            new ErpSerramenti.Calc.Bom.GeometryDimensions(60, 80, 8, 10), openings, false);

        var png = WindowPngRenderer.Render(geometry, 75m, null, 400, 400);

        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);
    }
}
