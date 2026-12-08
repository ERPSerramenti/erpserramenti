using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Infrastructure.Profiles;
using Xunit;

namespace ErpSerramenti.Tests.Infrastructure;

/// <summary>
/// Test per l'importatore di sezioni DXF basato su ACadSharp.
/// </summary>
public sealed class AcadSectionImporterTests
{
    private readonly AcadSectionImporter importer = new();

    /// <summary>
    /// Importa un DXF con LwPolyline e Line e verifica dimensioni, conteggio entità e SVG.
    /// </summary>
    [Fact]
    public void Import_ValidDxf_ReturnsCorrectDimensionsAndEntityCount()
    {
        var doc = new CadDocument();
        doc.Entities.Add(new LwPolyline(
            new IVector[] { new XY(0, 0), new XY(70, 0), new XY(70, 80), new XY(0, 80) })
        { IsClosed = true });
        doc.Entities.Add(new Line(new XYZ(10, 10, 0), new XYZ(60, 10, 0)));

        using var ms = new MemoryStream();
        DxfWriter.Write(ms, doc, false, null, null);
        var bytes = ms.ToArray();

        var result = importer.Import("sezione.dxf", bytes);

        Assert.Equal(70, result.Width);
        Assert.Equal(80, result.Height);
        Assert.Equal(2, result.EntityCount);
        Assert.Contains("Z", result.SvgPath);
    }

    /// <summary>
    /// Importa un file con estensione .pdf e verifica che lanci DomainException.
    /// </summary>
    [Fact]
    public void Import_PdfExtension_ThrowsDomainException()
    {
        var bytes = new byte[] { 0x01, 0x02 };

        var ex = Assert.Throws<DomainException>(() => importer.Import("sezione.pdf", bytes));
        Assert.Contains("DXF", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Importa contenuto non valido come DXF e verifica che lanci DomainException.
    /// </summary>
    [Fact]
    public void Import_InvalidDxfContent_ThrowsDomainException()
    {
        var bytes = new byte[] { 0xFF, 0xFE, 0xFD, 0xFC, 0x00, 0x01, 0x02, 0x03 };

        var ex = Assert.Throws<DomainException>(() => importer.Import("sezione.dxf", bytes));
        Assert.Contains("Impossibile leggere il disegno", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Importa un DXF con un solo Circle e verifica che Width e Height siano il diametro.
    /// </summary>
    [Fact]
    public void Import_SingleCircle_ReturnsDiameterAsDimensions()
    {
        var doc = new CadDocument();
        doc.Entities.Add(new Circle(new XYZ(5, 5, 0), 5));

        using var ms = new MemoryStream();
        DxfWriter.Write(ms, doc, false, null, null);
        var bytes = ms.ToArray();

        var result = importer.Import("circle.dxf", bytes);

        Assert.Equal(10, result.Width);
        Assert.Equal(10, result.Height);
        Assert.Equal(1, result.EntityCount);
    }
}
