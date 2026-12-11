using System.Globalization;
using ErpSerramenti.Application.Production;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Document = MigraDoc.DocumentObjectModel.Document;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer PDF per la distinta vetri, basato su MigraDoc.
/// </summary>
public sealed class MigraDocGlassReportRenderer : IGlassReportPdfRenderer
{
    private static readonly CultureInfo It = new("it-IT");

    /// <inheritdoc/>
    public byte[] Render(GlassReport report)
    {
        SystemFontResolver.EnsureRegistered();

        var doc = BuildDocument(report);
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private Document BuildDocument(GlassReport report)
    {
        var doc = new Document();
        doc.Info.Title = "Distinta vetri " + report.Document.DisplayNumber;

        var style = doc.Styles["Normal"]!;
        style.Font.Name = "ErpSans";
        style.Font.Size = 9;

        var section = doc.AddSection();
        section.PageSetup = doc.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = "12mm";
        section.PageSetup.BottomMargin = "20mm";
        section.PageSetup.FooterDistance = "8mm"; // il piè di pagina non copre le tabelle
        section.PageSetup.LeftMargin = "12mm";
        section.PageSetup.RightMargin = "12mm";

        var fp = section.Footers.Primary.AddParagraph();
        fp.Format.Alignment = ParagraphAlignment.Center;
        fp.AddText("Pagina ");
        fp.AddPageField();
        fp.AddText(" di ");
        fp.AddNumPagesField();

        BuildContent(doc, section, report);

        return doc;
    }

    private static void BuildContent(Document doc, Section section, GlassReport report)
    {
        AddTitleBlock(doc, section, report);
        AddWarnings(doc, section, report);

        foreach (var group in report.Groups)
            AddGroupDetail(doc, section, report, group);
    }

    private static void AddTitleBlock(Document doc, Section section, GlassReport report)
    {
        var title = section.AddParagraph();
        title.AddFormattedText("DISTINTA VETRI", TextFormat.Bold);
        title.Format.Font.Size = 14;
        title.Format.SpaceAfter = "2mm";

        var subtitle = section.AddParagraph();
        var subText = $"Ordine N. {report.Document.DisplayNumber} del {report.Document.Date.ToString("dd/MM/yyyy", It)}";
        subText += $" – {report.Customer.Name}";
        if (!string.IsNullOrWhiteSpace(report.Document.Reference))
            subText += $" – Rif. {report.Document.Reference}";
        subtitle.AddText(subText);
        subtitle.Format.SpaceAfter = "1mm";

        var summaryP = section.AddParagraph();
        summaryP.AddText($"Vetri totali: {report.TotalPieces} pz · {report.TotalAreaM2.ToString("0.00", It)} m²");
        summaryP.Format.Font.Size = 9;
        summaryP.Format.SpaceAfter = "3mm";
    }

    private static void AddWarnings(Document doc, Section section, GlassReport report)
    {
        if (report.Warnings.Count == 0)
            return;

        foreach (var warning in report.Warnings)
        {
            var p = section.AddParagraph();
            p.AddText(warning);
            p.Format.Font.Color = Color.FromRgb(160, 0, 0);
            p.Format.SpaceAfter = "1mm";
        }

        section.AddParagraph().Format.SpaceAfter = "2mm";
    }

    private static void AddGroupDetail(Document doc, Section section, GlassReport report, GlassGroup group)
    {
        var titleP = section.AddParagraph();
        titleP.Format.PageBreakBefore = group != report.Groups[0];
        titleP.Format.SpaceBefore = "6mm";
        titleP.AddFormattedText($"{group.Code} – {group.Description}", TextFormat.Bold);
        titleP.Format.Font.Size = 12;
        titleP.Format.SpaceAfter = "1mm";

        var infoP = section.AddParagraph();
        var infoText = $"Spessore {group.ThicknessMm.ToString("0.#", It)} mm";
        if (!string.IsNullOrWhiteSpace(group.Composition))
            infoText += $" · {group.Composition}";
        infoP.AddText(infoText);
        infoP.Format.SpaceAfter = "3mm";

        AddGlassTable(doc, section, group);
    }

    private static void AddGlassTable(Document doc, Section section, GlassGroup group)
    {
        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 8;

        table.AddColumn("22mm");
        table.AddColumn("24mm");
        table.AddColumn("30mm");
        table.AddColumn("18mm");
        table.AddColumn("20mm");
        table.AddColumn("56mm");

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Format.Font.Bold = true;
        header.Shading.Color = Color.FromRgb(230, 230, 230);

        header.Cells[0].AddParagraph("Posizione");
        header.Cells[1].AddParagraph("Larghezza mm");
        header.Cells[2].AddParagraph("Altezza mm");
        header.Cells[3].AddParagraph("Quantità");
        header.Cells[4].AddParagraph("m²");
        header.Cells[5].AddParagraph("Forma");

        foreach (var row in group.Rows)
        {
            var r = table.AddRow();
            r.Cells[0].AddParagraph(row.Position);

            var wP = r.Cells[1].AddParagraph(row.WidthMm.ToString("0.#", It));
            wP.Format.Alignment = ParagraphAlignment.Right;

            var hP = r.Cells[2].AddParagraph(row.HeightText);
            hP.Format.Alignment = ParagraphAlignment.Right;

            var qP = r.Cells[3].AddParagraph(row.Quantity.ToString(It));
            qP.Format.Alignment = ParagraphAlignment.Right;

            var aP = r.Cells[4].AddParagraph(row.AreaM2.ToString("0.000", It));
            aP.Format.Alignment = ParagraphAlignment.Right;

            // Vetri inclinati o ad arco: disegno quotato per il taglio
            if (row.RadiusMm is not null || (row.HeightRightMm is decimal hr && hr != row.HeightMm))
            {
                var png = GlassShapePngRenderer.Render(row.WidthMm, row.HeightMm, row.HeightRightMm ?? row.HeightMm, row.RadiusMm);
                var img = r.Cells[5].AddParagraph().AddImage("base64:" + Convert.ToBase64String(png));
                img.Width = "54mm";
                img.LockAspectRatio = true;
            }
            else
            {
                r.Cells[5].AddParagraph("rettangolare");
            }
        }

        var totalRow = table.AddRow();
        totalRow.Format.Font.Bold = true;

        totalRow.Cells[0].AddParagraph("Totale");
        totalRow.Cells[1].AddParagraph("");
        totalRow.Cells[2].AddParagraph("");

        var tQtyP = totalRow.Cells[3].AddParagraph(group.TotalPieces.ToString(It));
        tQtyP.Format.Alignment = ParagraphAlignment.Right;

        var tAreaP = totalRow.Cells[4].AddParagraph(group.TotalAreaM2.ToString("0.000", It));
        tAreaP.Format.Alignment = ParagraphAlignment.Right;
    }
}
