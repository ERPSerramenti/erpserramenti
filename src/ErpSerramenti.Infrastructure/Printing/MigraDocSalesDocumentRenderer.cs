using System.Globalization;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Sales;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Document = MigraDoc.DocumentObjectModel.Document;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer PDF per documenti di vendita basato su MigraDoc.
/// </summary>
public sealed class MigraDocSalesDocumentRenderer : ISalesDocumentPdfRenderer
{
    private static readonly CultureInfo It = new("it-IT");

    /// <inheritdoc/>
    public byte[] Render(SalesDocumentPrintData data, bool includeCosts)
    {
        SystemFontResolver.EnsureRegistered();

        var doc = BuildDocument(data, includeCosts);
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();

        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private static Document BuildDocument(SalesDocumentPrintData data, bool includeCosts)
    {
        var doc = new Document();
        doc.Info.Title = data.Document.DisplayNumber;

        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = "ErpSans";
        normal.Font.Size = 9;

        var section = doc.AddSection();
        section.PageSetup = doc.DefaultPageSetup.Clone();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.TopMargin = Unit.FromMillimeter(15);
        section.PageSetup.BottomMargin = Unit.FromMillimeter(15);
        section.PageSetup.LeftMargin = Unit.FromMillimeter(15);
        section.PageSetup.RightMargin = Unit.FromMillimeter(15);

        AddFooter(section);
        AddHeader(doc, section, data);
        AddTitle(section, data);
        AddLinesTable(section, data, includeCosts);
        AddTotals(section, data, includeCosts);
        AddNotes(section, data);
        AddPositionDetails(section, data, includeCosts);

        return doc;
    }

    private static void AddFooter(Section section)
    {
        var f = section.Footers.Primary.AddParagraph();
        f.AddText("Pagina ");
        f.AddPageField();
        f.AddText(" di ");
        f.AddNumPagesField();
        f.Format.Alignment = ParagraphAlignment.Center;
    }

    private static void AddHeader(Document doc, Section section, SalesDocumentPrintData data)
    {
        var table = section.AddTable();
        table.Borders.Visible = false;
        table.Format.SpaceAfter = Unit.FromMillimeter(6);
        table.AddColumn(Unit.FromMillimeter(55 * 1.8));
        table.AddColumn(Unit.FromMillimeter(45 * 1.8));

        var headerRow = table.AddRow();
        var leftCell = headerRow.Cells[0];
        var rightCell = headerRow.Cells[1];

        // Company info
        var company = data.Company;
        var p = leftCell.AddParagraph();
        var nameRun = p.AddFormattedText(company?.Name ?? "Azienda");
        nameRun.Bold = true;
        nameRun.Size = 14;

        if (company is not null)
        {
            AddOptionalLine(p, company.Address);
            var cityLine = BuildCityLine(company.PostalCode, company.City, company.Province);
            AddOptionalLine(p, cityLine);
            AddOptionalLine(p, company.VatNumber is not null ? $"P.IVA: {company.VatNumber}" : null);
            AddOptionalLine(p, company.Email);
            AddOptionalLine(p, company.Phone is not null ? $"Tel: {company.Phone}" : null);
        }

        // Customer box
        var cp = rightCell.AddParagraph();
        cp.Format.Alignment = ParagraphAlignment.Left;
        cp.AddText("Spett.le");
        cp.AddLineBreak();
        var nameRun2 = cp.AddFormattedText(data.Customer.Name);
        nameRun2.Bold = true;

        var addr = data.Customer.Addresses.FirstOrDefault();
        if (addr is not null)
        {
            cp.AddLineBreak();
            cp.AddText(addr.Street);
            var cityLine = BuildCityLine(addr.PostalCode, addr.City, addr.Province);
            if (cityLine.Length > 0)
            {
                cp.AddLineBreak();
                cp.AddText(cityLine);
            }
        }

        if (!string.IsNullOrWhiteSpace(data.Customer.VatNumber))
        {
            cp.AddLineBreak();
            cp.AddText($"P.IVA: {data.Customer.VatNumber}");
        }
    }

    private static void AddTitle(Section section, SalesDocumentPrintData data)
    {
        var p = section.AddParagraph();
        p.Format.SpaceBefore = Unit.FromMillimeter(4);
        p.Format.SpaceAfter = Unit.FromMillimeter(4);
        p.Format.Alignment = ParagraphAlignment.Left;

        var kindLabel = data.Document.Kind == SalesDocumentKind.Quote ? "PREVENTIVO" : "ORDINE";
        var dateStr = data.Document.Date.ToString("dd/MM/yyyy", It);
        var titleText = $"{kindLabel} N. {data.Document.DisplayNumber} del {dateStr}";

        var run = p.AddFormattedText(titleText);
        run.Bold = true;
        run.Size = 12;

        if (!string.IsNullOrWhiteSpace(data.Document.Reference))
        {
            p.AddLineBreak();
            var refRun = p.AddFormattedText($"Riferimento: {data.Document.Reference}");
            refRun.Size = 9;
        }
    }

    private static void AddLinesTable(Section section, SalesDocumentPrintData data, bool includeCosts)
    {
        var lines = data.Document.Lines;

        var table = section.AddTable();
        table.Borders.Width = 0.5;
        table.Borders.Color = Colors.LightGray;
        table.Format.SpaceAfter = Unit.FromMillimeter(4);

        // Column widths
        var widths = includeCosts
            ? new double[] { 8, 30, 8, 12, 8, 12, 11, 11 }
            : new double[] { 8, 36, 10, 14, 10, 22 };

        foreach (var w in widths)
            table.AddColumn(Unit.FromMillimeter(w * 1.8));

        // Header row
        var headerRow = table.AddRow();
        headerRow.HeadingFormat = true;
        headerRow.Format.Font.Bold = true;
        headerRow.Shading.Color = Colors.LightGray;

        var headers = includeCosts
            ? new[] { "Pos.", "Descrizione", "Q.tà", "Prezzo unit.", "Sconto %", "Importo", "Costo", "Margine" }
            : new[] { "Pos.", "Descrizione", "Q.tà", "Prezzo unit.", "Sconto %", "Importo" };

        for (var i = 0; i < headers.Length; i++)
        {
            var cell = headerRow.Cells[i];
            cell.AddParagraph(headers[i]);
            if (i >= 2)
                cell.Format.Alignment = ParagraphAlignment.Right;
        }

        // Data rows
        foreach (var line in lines)
        {
            var row = table.AddRow();
            SetCellText(row, 0, line.Sequence.ToString(It));

            var descCell = row.Cells[1];
            var descPara = descCell.AddParagraph();
            descPara.AddText(line.Description);
            if (line.Configuration is not null)
            {
                descPara.AddLineBreak();
                var cfgRun = descPara.AddFormattedText(
                    $"L × H: {line.Configuration.WidthMm} × {line.Configuration.HeightMm} mm");
                cfgRun.Size = 8;
                cfgRun.Italic = true;
            }

            if (data.LineImages is not null && data.LineImages.TryGetValue(line.Id, out var imgBytes))
            {
                var imgPara = descCell.AddParagraph();
                var img = imgPara.AddImage("base64:" + Convert.ToBase64String(imgBytes));
                // Porte e foto verticali: altezza massima 45 mm; immagini orizzontali: larghezza 40 mm.
                using var codec = SkiaSharp.SKCodec.Create(new SkiaSharp.SKMemoryStream(imgBytes));
                if (codec is not null && codec.Info.Height > codec.Info.Width)
                    img.Height = Unit.FromMillimeter(45);
                else
                    img.Width = Unit.FromMillimeter(40);
                img.LockAspectRatio = true;
                imgPara.Format.SpaceBefore = Unit.FromMillimeter(2);
            }

            SetCellTextRight(row, 2, line.Quantity.ToString(It));
            SetCellTextRight(row, 3, line.UnitPrice.ToString("N2", It));
            SetCellTextRight(row, 4, line.DiscountPercent.ToString("N2", It));
            SetCellTextRight(row, 5, line.LineTotal.ToString("N2", It));

            if (includeCosts)
            {
                SetCellTextRight(row, 6, line.LineCost.ToString("N2", It));
                SetCellTextRight(row, 7, line.LineMargin.ToString("N2", It));
            }
        }
    }

    private static void AddTotals(Section section, SalesDocumentPrintData data, bool includeCosts)
    {
        var table = section.AddTable();
        table.Borders.Visible = false;
        table.Format.SpaceAfter = Unit.FromMillimeter(4);

        table.AddColumn(Unit.FromMillimeter(50 * 1.8));
        table.AddColumn(Unit.FromMillimeter(25 * 1.8));
        table.AddColumn(Unit.FromMillimeter(25 * 1.8));

        AddTotalRow(table, "Totale righe:", data.Document.LinesTotal.ToString("N2", It));

        if (data.Document.DiscountPercent > 0)
        {
            var label2 = $"Sconto {data.Document.DiscountPercent.ToString("N2", It)}%:";
            AddTotalRow(table, label2, $"-{data.Document.DiscountAmount.ToString("N2", It)}");
        }

        AddTotalRow(table, "Imponibile:", data.Document.Taxable.ToString("N2", It));
        AddTotalRow(table, $"IVA {data.Document.VatRate.ToString("N2", It)}%:", data.Document.VatAmount.ToString("N2", It));

        // Total row bold
        var totalRow = table.AddRow();
        var tp = totalRow.Cells[1].AddParagraph();
        var tr = tp.AddFormattedText("Totale:");
        tr.Bold = true;
        var tv = totalRow.Cells[2].AddParagraph();
        tv.Format.Alignment = ParagraphAlignment.Right;
        var tvr = tv.AddFormattedText(data.Document.Total.ToString("N2", It));
        tvr.Bold = true;

        if (includeCosts)
        {
            AddTotalRow(table, "Costo:", data.Document.TotalCost.ToString("N2", It));
            AddTotalRow(table, "Margine:", data.Document.Margin.ToString("N2", It));
            if (data.Document.MarginPercent.HasValue)
                AddTotalRow(table, "Margine %:", data.Document.MarginPercent.Value.ToString("N2", It) + "%");
        }
    }

    private static void AddNotes(Section section, SalesDocumentPrintData data)
    {
        if (string.IsNullOrWhiteSpace(data.Document.Notes))
            return;

        var p = section.AddParagraph();
        p.Format.SpaceBefore = Unit.FromMillimeter(4);
        var run = p.AddFormattedText("Note: ");
        run.Bold = true;
        p.AddText(data.Document.Notes);
    }

    /// <summary>
    /// Per ogni posizione di serramento: disegno, dettagli delle misure e tutti i materiali.
    /// </summary>
    private static void AddPositionDetails(Section section, SalesDocumentPrintData data, bool includeCosts)
    {
        if (data.Positions is null || data.Positions.Count == 0)
            return;

        var first = true;
        foreach (var line in data.Document.Lines)
        {
            if (!data.Positions.TryGetValue(line.Id, out var detail))
                continue;

            var title = section.AddParagraph();
            if (first)
                title.Format.PageBreakBefore = true;
            first = false;
            title.Format.SpaceBefore = Unit.FromMillimeter(4);
            title.Format.SpaceAfter = Unit.FromMillimeter(3);
            title.Format.KeepWithNext = true;
            var tr = title.AddFormattedText($"Posizione {line.Sequence} – {line.Description} (q.tà {line.Quantity})");
            tr.Bold = true;
            tr.Size = 11;

            // Disegno a sinistra, dettagli delle misure a destra
            var top = section.AddTable();
            top.Borders.Visible = false;
            top.KeepTogether = true;
            top.AddColumn(Unit.FromMillimeter(88));
            top.AddColumn(Unit.FromMillimeter(92));
            var row = top.AddRow();

            var png = WindowPngRenderer.Render(detail.Geometry, detail.SashFaceMm, detail.HandleHeightMm, 880, 880);
            var image = row.Cells[0].AddParagraph().AddImage("base64:" + Convert.ToBase64String(png));
            image.Width = Unit.FromMillimeter(85);
            image.LockAspectRatio = true;

            var details = row.Cells[1].Elements.AddTable();
            details.Borders.Width = 0.5;
            details.Borders.Color = Colors.LightGray;
            details.AddColumn(Unit.FromMillimeter(28));
            details.AddColumn(Unit.FromMillimeter(62));
            foreach (var d in detail.Details)
            {
                var dr = details.AddRow();
                dr.Cells[0].AddParagraph().AddFormattedText(d.Label).Bold = true;
                dr.Cells[1].AddParagraph(d.Value);
            }

            // Materiali
            var mt = section.AddParagraph();
            mt.Format.SpaceBefore = Unit.FromMillimeter(4);
            mt.Format.SpaceAfter = Unit.FromMillimeter(2);
            mt.Format.KeepWithNext = true;
            mt.AddFormattedText("Materiali per un pezzo").Bold = true;

            var mat = section.AddTable();
            mat.Borders.Width = 0.5;
            mat.Borders.Color = Colors.LightGray;
            mat.Format.Font.Size = 8;
            foreach (var w in new double[] { 20, 28, 62, 18, 52 })
                mat.AddColumn(Unit.FromMillimeter(w));
            var hr = mat.AddRow();
            hr.HeadingFormat = true;
            hr.Format.Font.Bold = true;
            hr.Shading.Color = Colors.LightGray;
            string[] headers = ["Tipo", "Codice", "Descrizione", "Q.tà", "Misura"];
            for (var i = 0; i < headers.Length; i++)
                hr.Cells[i].AddParagraph(headers[i]);
            foreach (var m in detail.Materials)
            {
                var r = mat.AddRow();
                r.Cells[0].AddParagraph(m.Kind);
                r.Cells[1].AddParagraph(m.Code);
                r.Cells[2].AddParagraph(m.Description);
                r.Cells[3].AddParagraph(m.Quantity);
                r.Cells[4].AddParagraph(m.Measure);
            }

            if (includeCosts)
            {
                var cp = section.AddParagraph();
                cp.Format.SpaceBefore = Unit.FromMillimeter(2);
                cp.Format.Alignment = ParagraphAlignment.Right;
                cp.AddText($"Costo per pezzo: {detail.MaterialCost.ToString("N2", It)}");
            }

            var sep = section.AddParagraph();
            sep.Format.SpaceAfter = Unit.FromMillimeter(6);
        }
    }

    private static void AddTotalRow(Table table, string label, string value)
    {
        var row = table.AddRow();
        row.Cells[1].AddParagraph().AddText(label);
        var vp = row.Cells[2].AddParagraph();
        vp.Format.Alignment = ParagraphAlignment.Right;
        vp.AddText(value);
    }

    private static void SetCellText(Row row, int index, string text)
    {
        row.Cells[index].AddParagraph().AddText(text);
    }

    private static void SetCellTextRight(Row row, int index, string text)
    {
        var p = row.Cells[index].AddParagraph();
        p.Format.Alignment = ParagraphAlignment.Right;
        p.AddText(text);
    }

    private static void AddOptionalLine(Paragraph p, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;
        p.AddLineBreak();
        p.AddText(text);
    }

    private static string BuildCityLine(string? postalCode, string? city, string? province)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(postalCode))
            parts.Add(postalCode);
        if (!string.IsNullOrWhiteSpace(city))
            parts.Add(city);
        if (!string.IsNullOrWhiteSpace(province))
            parts.Add($"({province})");
        return string.Join(" ", parts);
    }
}
