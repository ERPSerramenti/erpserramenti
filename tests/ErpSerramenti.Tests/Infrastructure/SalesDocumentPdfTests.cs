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
}
