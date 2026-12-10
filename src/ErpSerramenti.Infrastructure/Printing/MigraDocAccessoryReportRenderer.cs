using System.Globalization;
using ErpSerramenti.Application.Production;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Document = MigraDoc.DocumentObjectModel.Document;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer PDF per la distinta accessori, basato su MigraDoc.
/// </summary>
public sealed class MigraDocAccessoryReportRenderer : IAccessoryReportPdfRenderer
{
    private static readonly CultureInfo It = new("it-IT");

    /// <inheritdoc/>
    public byte[] Render(AccessoryReport report)
    {
        SystemFontResolver.EnsureRegistered();

        var doc = BuildDocument(report);
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private Document BuildDocument(AccessoryReport report)
    {
        var doc = new Document();
        doc.Info.Title = "Distinta accessori " + report.Document.DisplayNumber;

        var style = doc.Styles["Normal"]!;
        style.Font.Name = "ErpSans";
        style.Font.Size = 9;

        var section = doc.AddSection();
        section.PageSetup = doc.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = "12mm";
        section.PageSetup.BottomMargin = "20mm";
        section.PageSetup.FooterDistance = "8mm";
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

    private static void BuildContent(Document doc, Section section, AccessoryReport report)
    {
        AddTitleBlock(doc, section, report);
        AddWarnings(doc, section, report);

        foreach (var group in report.Groups)
            AddGroupDetail(doc, section, report, group);
    }

    private static void AddTitleBlock(Document doc, Section section, AccessoryReport report)
    {
        var title = section.AddParagraph();
        title.AddFormattedText("DISTINTA ACCESSORI", TextFormat.Bold);
        title.Format.Font.Size = 14;
        title.Format.SpaceAfter = "2mm";

        var subtitle = section.AddParagraph();
        var subText = $"Ordine N. {report.Document.DisplayNumber} del {report.Document.Date.ToString("dd/MM/yyyy", It)}";
        subText += $" – {report.Customer.Name}";
        if (!string.IsNullOrWhiteSpace(report.Document.Reference))
            subText += $" – Rif. {report.Document.Reference}";
        subtitle.AddText(subText);
        subtitle.Format.SpaceAfter = "3mm";
    }

    private static void AddWarnings(Document doc, Section section, AccessoryReport report)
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

    private static void AddGroupDetail(Document doc, Section section, AccessoryReport report, AccessoryGroup group)
    {
        var titleP = section.AddParagraph();
        titleP.Format.SpaceBefore = "6mm";
        titleP.Format.KeepWithNext = true;
        titleP.AddFormattedText($"{group.Code} – {group.Name}", TextFormat.Bold);
        titleP.Format.Font.Size = 12;
        titleP.Format.SpaceAfter = "1mm";

        var infoP = section.AddParagraph();
        var infoText = $"{group.Category} · totale {group.TotalQuantity.ToString("0.##", It)} {group.Unit}";
        infoP.AddText(infoText);
        infoP.Format.SpaceAfter = "3mm";

        AddAccessoryTable(doc, section, group);
    }

    private static void AddAccessoryTable(Document doc, Section section, AccessoryGroup group)
    {
        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 8;

        table.AddColumn("25mm");
        table.AddColumn("25mm");
        table.AddColumn("25mm");
        table.AddColumn("25mm");
        table.AddColumn("25mm");
        table.AddColumn("25mm");

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Format.Font.Bold = true;
        header.Shading.Color = Color.FromRgb(230, 230, 230);

        header.Cells[0].AddParagraph("Posizione");
        header.Cells[1].AddParagraph("Larghezza mm");
        header.Cells[2].AddParagraph("Altezza mm");
        header.Cells[3].AddParagraph("Profondità mm");
        header.Cells[4].AddParagraph("Pezzi finestra");
        header.Cells[5].AddParagraph($"Quantità ({group.Unit})");

        foreach (var row in group.Rows)
        {
            var r = table.AddRow();
            r.Cells[0].AddParagraph(row.Position);

            var wP = r.Cells[1].AddParagraph(row.WidthMm.ToString("0.#", It));
            wP.Format.Alignment = ParagraphAlignment.Right;

            var hP = r.Cells[2].AddParagraph(row.HeightMm.ToString("0.#", It));
            hP.Format.Alignment = ParagraphAlignment.Right;

            var dP = r.Cells[3].AddParagraph(row.DepthMm.HasValue ? row.DepthMm.Value.ToString("0.#", It) : "");
            dP.Format.Alignment = ParagraphAlignment.Right;

            var pP = r.Cells[4].AddParagraph(row.Pieces.ToString(It));
            pP.Format.Alignment = ParagraphAlignment.Right;

            var qP = r.Cells[5].AddParagraph(row.Quantity.ToString("0.##", It));
            qP.Format.Alignment = ParagraphAlignment.Right;
        }

        var totalRow = table.AddRow();
        totalRow.Format.Font.Bold = true;

        totalRow.Cells[0].AddParagraph("Totale");
        totalRow.Cells[1].AddParagraph("");
        totalRow.Cells[2].AddParagraph("");
        totalRow.Cells[3].AddParagraph("");

        var totalPieces = group.Rows.Sum(r => r.Pieces);
        var tPiecesP = totalRow.Cells[4].AddParagraph(totalPieces.ToString(It));
        tPiecesP.Format.Alignment = ParagraphAlignment.Right;

        var tQtyP = totalRow.Cells[5].AddParagraph(group.TotalQuantity.ToString("0.##", It));
        tQtyP.Format.Alignment = ParagraphAlignment.Right;
    }
}
