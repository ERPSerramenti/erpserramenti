using System.Globalization;
using ErpSerramenti.Application.Production;
using ErpSerramenti.Calc.Cutting;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Document = MigraDoc.DocumentObjectModel.Document;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer PDF per il report di ottimizzazione del taglio dei profili, basato su MigraDoc.
/// </summary>
public sealed class MigraDocCuttingReportRenderer : ICuttingReportPdfRenderer
{
    private static readonly CultureInfo It = new("it-IT");

    /// <inheritdoc/>
    public byte[] Render(CuttingReport report)
    {
        SystemFontResolver.EnsureRegistered();

        var doc = BuildDocument(report);
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private Document BuildDocument(CuttingReport report)
    {
        var doc = new Document();
        doc.Info.Title = "Taglio profili " + report.Document.DisplayNumber;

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

    private static void BuildContent(Document doc, Section section, CuttingReport report)
    {
        AddTitleBlock(doc, section, report);
        AddWarnings(doc, section, report);
        AddSummaryTable(doc, section, report);

        foreach (var group in report.Profiles)
            AddProfileDetail(doc, section, report, group);
    }

    private static void AddTitleBlock(Document doc, Section section, CuttingReport report)
    {
        var title = section.AddParagraph();
        title.AddFormattedText("OTTIMIZZAZIONE TAGLIO PROFILI", TextFormat.Bold);
        title.Format.Font.Size = 14;
        title.Format.SpaceAfter = "2mm";

        var subtitle = section.AddParagraph();
        var subText = $"Ordine N. {report.Document.DisplayNumber} del {report.Document.Date.ToString("dd/MM/yyyy", It)}";
        subText += $" – {report.Customer.Name}";
        if (!string.IsNullOrWhiteSpace(report.Document.Reference))
            subText += $" – Rif. {report.Document.Reference}";
        subtitle.AddText(subText);
        subtitle.Format.SpaceAfter = "1mm";

        var s = report.Settings;
        var paramsLine = section.AddParagraph();
        paramsLine.AddText($"Lama {s.BladeKerfMm.ToString("0.#", It)} mm · Intestatura {s.HeadTrimMm.ToString("0.#", It)} mm · Sfrido riutilizzabile da {s.MinReusableOffcutMm.ToString("0", It)} mm");
        paramsLine.Format.Font.Size = 8;
        paramsLine.Format.SpaceAfter = "3mm";
    }

    private static void AddWarnings(Document doc, Section section, CuttingReport report)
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

    private static void AddSummaryTable(Document doc, Section section, CuttingReport report)
    {
        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 9;

        table.AddColumn("30mm");
        table.AddColumn("62mm");
        table.AddColumn("22mm");
        table.AddColumn("18mm");
        table.AddColumn("22mm");
        table.AddColumn("32mm");

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Format.Font.Bold = true;
        header.Shading.Color = Color.FromRgb(230, 230, 230);

        header.Cells[0].AddParagraph("Profilo");
        header.Cells[1].AddParagraph("Descrizione");
        header.Cells[2].AddParagraph("Barra mm");
        header.Cells[3].AddParagraph("Barre");
        header.Cells[4].AddParagraph("Metri usati");
        header.Cells[5].AddParagraph("Sfrido %");

        foreach (var g in report.Profiles)
        {
            var row = table.AddRow();
            row.Cells[0].AddParagraph(g.Code);
            row.Cells[1].AddParagraph(g.Description);
            row.Cells[2].AddParagraph(g.BarLengthMm.ToString("0", It));
            row.Cells[3].AddParagraph(g.Plan.BarCount.ToString(It));
            row.Cells[4].AddParagraph((g.Plan.TotalUsedMm / 1000m).ToString("0.00", It));
            row.Cells[5].AddParagraph(g.Plan.WastePercent.ToString("0.0", It) + " %");
        }

        section.AddParagraph().Format.SpaceAfter = "2mm";
    }

    private static void AddProfileDetail(Document doc, Section section, CuttingReport report, CuttingProfileGroup group)
    {
        var titleP = section.AddParagraph();
        // Ogni profilo su una pagina nuova, tranne il primo che segue il riepilogo
        titleP.Format.PageBreakBefore = group != report.Profiles[0];
        titleP.Format.SpaceBefore = "6mm";
        titleP.AddFormattedText($"{group.Code} – {group.Description}", TextFormat.Bold);
        titleP.Format.Font.Size = 12;
        titleP.Format.SpaceAfter = "1mm";

        var infoP = section.AddParagraph();
        infoP.AddText($"Barre da {group.BarLengthMm.ToString("0", It)} mm: {group.Plan.BarCount} · Sfrido {group.Plan.WastePercent.ToString("0.0", It)} %");
        infoP.Format.SpaceAfter = "3mm";

        foreach (var bar in group.Plan.Bars)
            AddBarDetail(doc, section, report, bar);

        if (group.Plan.Unplaceable.Count > 0)
        {
            var unplaceableP = section.AddParagraph();
            var items = string.Join(", ", group.Plan.Unplaceable.Select(p =>
                $"{p.LengthMm.ToString("0", It)} mm {p.Label}"));
            unplaceableP.AddText("Pezzi più lunghi della barra: " + items);
            unplaceableP.Format.Font.Color = Color.FromRgb(160, 0, 0);
            unplaceableP.Format.SpaceBefore = "2mm";
            unplaceableP.Format.SpaceAfter = "3mm";
        }

        AddCutListTable(doc, section, group);
    }

    private static void AddBarDetail(Document doc, Section section, CuttingReport report, OptimizedBar bar)
    {
        var barP = section.AddParagraph();
        barP.Format.KeepWithNext = true;
        barP.Format.SpaceBefore = "3mm";
        barP.AddFormattedText($"Barra {bar.Number}", TextFormat.Bold);
        barP.AddText($"  – usati {bar.UsedMm.ToString("0", It)} mm, ");
        barP.AddText(bar.OffcutReusable
            ? $"avanzo riutilizzabile {bar.OffcutMm.ToString("0", It)} mm"
            : $"sfrido {bar.OffcutMm.ToString("0", It)} mm");

        var png = BarDiagramPngRenderer.Render(bar, report.Settings, 1860, 110);
        var imgP = section.AddParagraph();
        imgP.Format.KeepWithNext = true;
        var img = imgP.AddImage("base64:" + Convert.ToBase64String(png));
        img.Width = Unit.FromMillimeter(186);
        img.LockAspectRatio = true;

        var cutsP = section.AddParagraph();
        cutsP.Format.Font.Size = 8;
        cutsP.Format.SpaceAfter = "2mm";
        var cutTexts = bar.Pieces.Select((pp, i) =>
        {
            var pc = pp.Piece;
            return $"{i + 1}) {pc.LengthMm.ToString("0.#", It)} ({pc.AngleStart.ToString("0.#", It)}°/{pc.AngleEnd.ToString("0.#", It)}°) {pc.Label}";
        });
        cutsP.AddText(string.Join("  ·  ", cutTexts));
    }

    private static void AddCutListTable(Document doc, Section section, CuttingProfileGroup group)
    {
        var labelP = section.AddParagraph();
        labelP.AddFormattedText("Distinta tagli", TextFormat.Bold);
        labelP.Format.Font.Size = 9;
        labelP.Format.SpaceBefore = "3mm";
        labelP.Format.SpaceAfter = "1mm";
        labelP.Format.KeepWithNext = true; // il titolo resta con la tabella

        var table = section.AddTable();
        table.Borders.Color = Color.FromRgb(200, 200, 200);
        table.Borders.Width = 0.5;
        table.Format.Font.Size = 8;

        table.AddColumn("30mm");
        table.AddColumn("35mm");
        table.AddColumn("35mm");
        table.AddColumn("40mm");
        table.AddColumn("20mm");

        var header = table.AddRow();
        header.HeadingFormat = true;
        header.Format.Font.Bold = true;
        header.Shading.Color = Color.FromRgb(230, 230, 230);

        header.Cells[0].AddParagraph("Posizione");
        header.Cells[1].AddParagraph("Elemento");
        header.Cells[2].AddParagraph("Lunghezza mm");
        header.Cells[3].AddParagraph("Angoli");
        header.Cells[4].AddParagraph("Q.tà");

        foreach (var cut in group.Cuts)
        {
            var row = table.AddRow();
            row.Cells[0].AddParagraph(cut.Position);
            row.Cells[1].AddParagraph(cut.Role);

            var lenP = row.Cells[2].AddParagraph(cut.LengthMm.ToString("0.#", It));
            lenP.Format.Alignment = ParagraphAlignment.Right;

            row.Cells[3].AddParagraph($"{cut.AngleStart.ToString("0.#", It)}° / {cut.AngleEnd.ToString("0.#", It)}°");

            var qtyP = row.Cells[4].AddParagraph(cut.Quantity.ToString(It));
            qtyP.Format.Alignment = ParagraphAlignment.Right;
        }
    }
}
