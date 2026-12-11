using System.Globalization;
using ErpSerramenti.Application.Production;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Document = MigraDoc.DocumentObjectModel.Document;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer PDF per la distinta archi, basato su MigraDoc.
/// </summary>
public sealed class MigraDocArcReportRenderer : IArcReportPdfRenderer
{
    private static readonly CultureInfo It = new("it-IT");

    /// <inheritdoc/>
    public byte[] Render(ArcReport report)
    {
        SystemFontResolver.EnsureRegistered();

        var doc = BuildDocument(report);
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        foreach (var row in report.Rows)
            ArcTemplatePages.Add(renderer.PdfDocument, row, $"{row.Position} – {row.Role} {row.Code}");

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private Document BuildDocument(ArcReport report)
    {
        var doc = new Document();
        doc.Info.Title = "Archi da calandrare e comporre " + report.Document.DisplayNumber;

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

    private static void BuildContent(Document doc, Section section, ArcReport report)
    {
        AddTitleBlock(doc, section, report);
        AddIntroText(doc, section);
        AddWarnings(doc, section, report);

        foreach (var row in report.Rows)
            AddRowDetail(doc, section, row);
    }

    private static void AddTitleBlock(Document doc, Section section, ArcReport report)
    {
        var title = section.AddParagraph();
        title.AddFormattedText("ARCHI DA CALANDRARE E COMPORRE", TextFormat.Bold);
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

    private static void AddIntroText(Document doc, Section section)
    {
        var p = section.AddParagraph();
        p.AddText("Per ogni pezzo curvo: misure dell'arco e, nelle pagine finali, la sagoma in scala 1:1 da stampare al 100% (senza adattare alla pagina) e unire con nastro adesivo seguendo le crocette.");
        p.Format.SpaceAfter = "3mm";
    }

    private static void AddWarnings(Document doc, Section section, ArcReport report)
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

    private static void AddRowDetail(Document doc, Section section, ArcReportRow r)
    {
        var headerP = section.AddParagraph();
        headerP.Format.SpaceBefore = "6mm";
        headerP.Format.KeepWithNext = true;
        headerP.AddFormattedText($"{r.Position} – {r.Role} {r.Code} – {r.Description} ({r.MaterialLabel}) – {r.Quantity} pz", TextFormat.Bold);
        headerP.Format.Font.Size = 11;
        headerP.Format.SpaceAfter = "1mm";

        AddArcTable(section, r);

        if (r.Wood is not null)
            AddWoodTable(section, r);
        else
            AddNonWoodNote(section);
    }

    private static void AddArcTable(Section section, ArcReportRow r)
    {
        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 8;

        table.AddColumn("6cm");
        table.AddColumn("6cm");

        AddArcRow(table, "Raggio esterno", r.Arc.OuterRadiusMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Raggio interno", r.Arc.InnerRadiusMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Larghezza profilo", r.FaceWidthMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Angolo dell'arco", r.Arc.AngleDeg.ToString("0.#", It) + " °");
        AddArcRow(table, "Sviluppo esterno", r.Arc.OuterLengthMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Sviluppo interno", r.Arc.InnerLengthMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Corda esterna", r.Arc.ChordMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Freccia esterna", r.Arc.RiseMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Corda interna", r.Arc.InnerChordMm.ToString("0.#", It) + " mm");
        AddArcRow(table, "Freccia interna", r.Arc.InnerRiseMm.ToString("0.#", It) + " mm");

        section.AddParagraph().Format.SpaceAfter = "2mm";
    }

    private static void AddArcRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.Cells[0].AddParagraph(label);
        var vP = row.Cells[1].AddParagraph(value);
        vP.Format.Alignment = ParagraphAlignment.Right;
    }

    private static void AddWoodTable(Section section, ArcReportRow r)
    {
        var wood = r.Wood!;

        var titleP = section.AddParagraph();
        titleP.Format.KeepWithNext = true;
        titleP.AddFormattedText("Composizione in legno", TextFormat.Bold);
        titleP.Format.Font.Size = 9;
        titleP.Format.SpaceAfter = "1mm";

        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 8;

        table.AddColumn("6cm");
        table.AddColumn("6cm");

        var totalSegments = wood.Count * r.Quantity;
        AddWoodRow(table, "Tronchetti", $"{wood.Count} pz per pezzo ({totalSegments} in totale)");
        AddWoodRow(table, "Angolo di ogni tronchetto", wood.SegmentAngleDeg.ToString("0.#", It) + " °");
        AddWoodRow(table, "Taglio di testa", wood.EndCutAngleDeg.ToString("0.#", It) + " ° per lato (taglio radiale)");
        AddWoodRow(table, "Lunghezza del tronchetto", wood.BlankLengthMm.ToString("0.#", It) + " mm (corda esterna)");
        AddWoodRow(table, "Larghezza minima della tavola", wood.BlankWidthMm.ToString("0.#", It) + " mm");

        section.AddParagraph().Format.SpaceAfter = "2mm";
    }

    private static void AddWoodRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.Cells[0].AddParagraph(label);
        var vP = row.Cells[1].AddParagraph(value);
        vP.Format.Alignment = ParagraphAlignment.Right;
    }

    private static void AddNonWoodNote(Section section)
    {
        var p = section.AddParagraph();
        p.AddFormattedText("Calandrare il profilo dritto lungo lo sviluppo esterno al raggio esterno indicato; controllare con la sagoma.", TextFormat.Italic);
        p.Format.SpaceAfter = "2mm";
    }
}
