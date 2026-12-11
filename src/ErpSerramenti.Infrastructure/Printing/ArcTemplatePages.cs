using ErpSerramenti.Application.Production;
using ErpSerramenti.Calc.Bom;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Disegna la sagoma dell'arco in scala 1:1 su più pagine A4 verticali.
/// </summary>
internal static class ArcTemplatePages
{
    /// <summary>
    /// Aggiunge al documento PDF le pagine con la sagoma dell'arco in scala 1:1.
    /// </summary>
    /// <param name="pdf">Documento PDF su cui aggiungere le pagine.</param>
    /// <param name="row">Dati dell'arco (raggi, angolo, corda, materiale).</param>
    /// <param name="title">Titolo del report da mostrare in intestazione.</param>
    public static void Add(PdfDocument pdf, ArcReportRow row, string title)
    {
        double mm(double v) => v * 72.0 / 25.4;

        double outerR = (double)row.Arc.OuterRadiusMm;
        double innerR = (double)row.Arc.InnerRadiusMm;
        double angleDeg = (double)row.Arc.AngleDeg;
        double chordMm = (double)row.Arc.ChordMm;
        double halfAngle = angleDeg / 2.0;

        double minX = -chordMm / 2.0;
        double maxY = outerR;
        double minY = innerR * Math.Cos(halfAngle * Math.PI / 180.0);

        double W = chordMm + 30.0;
        double H = maxY - minY + 30.0;

        int cols = (int)Math.Ceiling(W / 180.0);
        int rows = (int)Math.Ceiling(H / 257.0);
        int total = cols * rows;

        // Punti dell'arco esterno e interno (centrati in 0,0, Y verso l'alto)
        IReadOnlyList<(decimal X, decimal Y)> outerPts = ArcBending.ArcPoints(row.Arc.OuterRadiusMm, row.Arc.AngleDeg, 120);
        IReadOnlyList<(decimal X, decimal Y)> innerPts = ArcBending.ArcPoints(row.Arc.InnerRadiusMm, row.Arc.AngleDeg, 120);

        // Conversione in coordinate disegno (Y verso il basso, bordo 15 mm)
        static (double X, double Y) ToDraw(double x, double y, double minX, double maxY)
            => (x - minX + 15.0, maxY - y + 15.0);

        var outerDraw = new List<(double X, double Y)>(outerPts.Count);
        foreach (var (x, y) in outerPts)
            outerDraw.Add(ToDraw((double)x, (double)y, minX, maxY));

        var innerDraw = new List<(double X, double Y)>(innerPts.Count);
        foreach (var (x, y) in innerPts)
            innerDraw.Add(ToDraw((double)x, (double)y, minX, maxY));

        // Estremi per i raggi terminali
        var outerStart = outerDraw[0];
        var outerEnd = outerDraw[^1];
        var innerStart = innerDraw[0];
        var innerEnd = innerDraw[^1];

        // Corda esterna (linea tra gli estremi dell'arco esterno)
        var chordStart = outerStart;
        var chordEnd = outerEnd;

        // Linee radiali per giunti legno
        var radialLines = new List<((double X1, double Y1), (double X2, double Y2))>();
        if (row.IsWood && row.Wood is { } wood && wood.Count > 1)
        {
            int count = wood.Count;
            for (int i = 1; i < count; i++)
            {
                double a = (-halfAngle + i * angleDeg / count) * Math.PI / 180.0;
                double sinA = Math.Sin(a);
                double cosA = Math.Cos(a);

                var (ix, iy) = ToDraw(innerR * sinA, innerR * cosA, minX, maxY);
                var (ox, oy) = ToDraw(outerR * sinA, outerR * cosA, minX, maxY);
                radialLines.Add(((ix, iy), (ox, oy)));
            }
        }

        // Crocette di riferimento ogni 50 mm
        var crosses = new List<(double X, double Y)>();
        for (double cx = 0.0; cx <= W; cx += 50.0)
        {
            for (double cy = 0.0; cy <= H; cy += 50.0)
            {
                crosses.Add((cx + 15.0, cy + 15.0));
            }
        }

        int pageNum = 0;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                pageNum++;

                var page = pdf.AddPage();
                page.Size = PdfSharp.PageSize.A4;

                using var gfx = XGraphics.FromPdfPage(page);

                // --- Intestazione (fuori dal clip) ---
                gfx.DrawString(
                    $"{title} – sagoma 1:1 – foglio {pageNum} di {total} (riga {r + 1}, colonna {c + 1})",
                    new XFont("Arial", 9),
                    XBrushes.Black,
                    new XPoint(mm(15), mm(8)));

                // --- Righello di controllo in basso ---
                double rulerY = mm(285);
                double rulerX0 = mm(15);
                double rulerX1 = mm(115); // 100 mm
                var rulerPen = new XPen(XColors.Black, 0.5);
                gfx.DrawLine(rulerPen, rulerX0, rulerY, rulerX1, rulerY);
                for (double t = 0; t <= 100; t += 10)
                {
                    double tx = mm(15 + t);
                    gfx.DrawLine(rulerPen, tx, rulerY - mm(2), tx, rulerY + mm(2));
                }
                gfx.DrawString(
                    "Controllo: questa linea deve misurare 100 mm",
                    new XFont("Arial", 7),
                    XBrushes.Black,
                    new XPoint(mm(15), rulerY + mm(4)));

                // --- Area ritagliata con traslazione ---
                gfx.Save();
                gfx.IntersectClip(new XRect(mm(15), mm(20), mm(180), mm(257)));
                gfx.TranslateTransform(mm(15) - mm(c * 180.0), mm(20) - mm(r * 257.0));

                // Crocette di riferimento
                var crossPen = new XPen(XColors.Gray, 0.3);
                double crossHalf = mm(5);
                foreach (var (cx, cy) in crosses)
                {
                    gfx.DrawLine(crossPen, mm(cx) - crossHalf, mm(cy), mm(cx) + crossHalf, mm(cy));
                    gfx.DrawLine(crossPen, mm(cx), mm(cy) - crossHalf, mm(cx), mm(cy) + crossHalf);
                }

                // Arco esterno
                var blackPen = new XPen(XColors.Black, 0.6);
                DrawPolyline(gfx, blackPen, outerDraw, mm);

                // Arco interno
                DrawPolyline(gfx, blackPen, innerDraw, mm);

                // Raggio terminale sinistro (esterno → interno)
                gfx.DrawLine(blackPen, mm(outerStart.X), mm(outerStart.Y), mm(innerStart.X), mm(innerStart.Y));

                // Raggio terminale destro (interno → esterno)
                gfx.DrawLine(blackPen, mm(innerEnd.X), mm(innerEnd.Y), mm(outerEnd.X), mm(outerEnd.Y));

                // Corda esterna tratteggiata grigia
                var dashPen = new XPen(XColors.Gray, 0.4)
                {
                    DashStyle = XDashStyle.Dash
                };
                gfx.DrawLine(dashPen, mm(chordStart.X), mm(chordStart.Y), mm(chordEnd.X), mm(chordEnd.Y));

                // Linee radiali rosse per giunti legno
                if (radialLines.Count > 0)
                {
                    var redPen = new XPen(XColors.Red, 0.5);
                    foreach (var ((x1, y1), (x2, y2)) in radialLines)
                    {
                        gfx.DrawLine(redPen, mm(x1), mm(y1), mm(x2), mm(y2));
                    }
                }

                gfx.Restore();
            }
        }
    }

    /// <summary>
    /// Disegna una polilinea usando DrawLines.
    /// </summary>
    private static void DrawPolyline(XGraphics gfx, XPen pen, List<(double X, double Y)> points, Func<double, double> mm)
    {
        if (points.Count < 2) return;
        var xPoints = new XPoint[points.Count];
        for (int i = 0; i < points.Count; i++)
            xPoints[i] = new XPoint(mm(points[i].X), mm(points[i].Y));
        gfx.DrawLines(pen, xPoints);
    }
}
