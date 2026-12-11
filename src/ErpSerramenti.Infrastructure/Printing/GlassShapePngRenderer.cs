using System.Globalization;
using SkiaSharp;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderer per il disegno sagomato di un vetro con quote dimensionali,
/// usato nella distinta vetri da consegnare in officina.
/// </summary>
internal static class GlassShapePngRenderer
{
    /// <summary>
    /// Genera un'immagine PNG del vetro sagomato con le quote.
    /// </summary>
    /// <param name="widthMm">Larghezza del vetro in millimetri.</param>
    /// <param name="heightLeftMm">Altezza del lato sinistro in millimetri.</param>
    /// <param name="heightRightMm">Altezza del lato destro in millimetri.</param>
    /// <param name="radiusMm">Raggio dell'arco sul lato alto, o null per lato rettilineo.</param>
    /// <param name="pixelWidth">Larghezza dell'immagine in pixel.</param>
    /// <param name="pixelHeight">Altezza dell'immagine in pixel.</param>
    /// <returns>Byte dell'immagine PNG.</returns>
    public static byte[] Render(
        decimal widthMm,
        decimal heightLeftMm,
        decimal heightRightMm,
        decimal? radiusMm,
        int pixelWidth = 600,
        int pixelHeight = 520)
    {
        var W = (float)widthMm;
        var HL = (float)heightLeftMm;
        var HR = (float)heightRightMm;
        var R = radiusMm.HasValue ? (float)radiusMm.Value : (float?)null;

        // Coordinate mm con Y verso l'alto, origine in basso a sinistra.
        // A = (0, HL), B = (W, HR)
        var A = new SKPoint(0f, HL);
        var B = new SKPoint(W, HR);

        // --- Calcolo del lato alto ---
        var topPoints = new List<SKPoint>();
        float hMax;

        if (R is null)
        {
            // Lato alto rettilineo (trapezio)
            topPoints.Add(A);
            topPoints.Add(B);
            hMax = Math.Max(HL, HR);
        }
        else
        {
            var r = R.Value;
            var M = new SKPoint((A.X + B.X) / 2f, (A.Y + B.Y) / 2f);
            var dx = B.X - A.X;
            var dy = B.Y - A.Y;
            var d = MathF.Sqrt(dx * dx + dy * dy);
            var halfD = d / 2f;
            var hSq = r * r - halfD * halfD;
            var h = hSq > 0 ? MathF.Sqrt(hSq) : 0f;

            // Normale unitaria di AB ruotata di 90° (perpendicolare)
            // AB = (dx, dy), perpendicolari: (-dy, dx) e (dy, -dx)
            var n1 = new SKPoint(-dy / d, dx / d);
            var n2 = new SKPoint(dy / d, -dx / d);

            var C1 = new SKPoint(M.X + h * n1.X, M.Y + h * n1.Y);
            var C2 = new SKPoint(M.X + h * n2.X, M.Y + h * n2.Y);

            // Scegli il centro con Y minore (sotto l'arco)
            var C = C1.Y <= C2.Y ? C1 : C2;

            // Angoli da C verso A e B
            var angleA = MathF.Atan2(A.Y - C.Y, A.X - C.X);
            var angleB = MathF.Atan2(B.Y - C.Y, B.X - C.X);

            // Campiona 80 punti in senso orario (angolo decrescente)
            // Gestisce il salto di 2π
            const int samples = 80;
            var startAngle = angleA;
            var endAngle = angleB;

            // In senso orario l'angolo deve diminuire; se endAngle > startAngle, sottrai 2π
            if (endAngle >= startAngle)
                endAngle -= 2f * MathF.PI;

            for (int i = 0; i <= samples; i++)
            {
                var t = (float)i / samples;
                var angle = startAngle + t * (endAngle - startAngle);
                var px = C.X + r * MathF.Cos(angle);
                var py = C.Y + r * MathF.Sin(angle);
                topPoints.Add(new SKPoint(px, py));
            }

            // Altezza massima: Cy + R se Cx è tra 0 e W, altrimenti max(HL, HR)
            hMax = (C.X >= 0 && C.X <= W) ? C.Y + r : Math.Max(HL, HR);
        }

        // --- Calcolo scala e margini ---
        const float marginLeft = 150f;
        const float marginRight = 150f;
        const float marginTop = 40f;
        const float marginBottom = 70f;

        var availW = pixelWidth - marginLeft - marginRight;
        var availH = pixelHeight - marginTop - marginBottom;

        var scale = Math.Min(availW / W, availH / hMax);

        // Centra orizzontalmente
        var drawW = W * scale;
        var offsetX = marginLeft + (availW - drawW) / 2f;
        var offsetY = marginTop + availH; // Y del fondo (in coordinate pixel Y verso il basso)

        // Conversione da coordinate mm (Y su) a pixel (Y giù)
        SKPoint ToPixel(SKPoint p) => new(
            offsetX + p.X * scale,
            offsetY - p.Y * scale);

        // --- Costruzione del poligono completo ---
        var polygon = new SKPath();
        // Vertici in ordine: (0,0) -> (W,0) -> lato alto -> (0,HL) -> chiudi
        var p00 = ToPixel(new SKPoint(0, 0));
        var pW0 = ToPixel(new SKPoint(W, 0));

        polygon.MoveTo(p00);
        polygon.LineTo(pW0);

        // Lato alto: da (W,HR) a (0,HL) — i topPoints vanno da A=(0,HL) a B=(W,HR),
        // quindi li percorriamo in ordine inverso per chiudere il poligono
        for (int i = topPoints.Count - 1; i >= 0; i--)
        {
            polygon.LineTo(ToPixel(topPoints[i]));
        }

        polygon.Close();

        // --- Rendering ---
        var imageInfo = new SKImageInfo(pixelWidth, pixelHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(imageInfo);
        var canvas = surface!.Canvas;

        // Sfondo bianco
        canvas.Clear(SKColors.White);

        // Riempimento azzurro chiaro
        using var fillPaint = new SKPaint
        {
            Color = new SKColor(0xDC, 0xEF, 0xFB),
            Style = SKPaintStyle.Fill,
            IsAntialias = true
        };
        canvas.DrawPath(polygon, fillPaint);

        // Bordo nero 2 px
        using var strokePaint = new SKPaint
        {
            Color = SKColors.Black,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 2f,
            IsAntialias = true
        };
        canvas.DrawPath(polygon, strokePaint);

        // --- Quote ---
        var ci = CultureInfo.GetCultureInfo("it-IT");
        using var font = new SKFont(SKTypeface.Default, 36f);
        using var textPaint = new SKPaint
        {
            Color = new SKColor(0x44, 0x44, 0x44),
            IsAntialias = true
        };
        using var dimPaint = new SKPaint
        {
            Color = new SKColor(0x44, 0x44, 0x44),
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true
        };

        // Funzione locale per disegnare una linea di quota con trattini alle estremità
        void DrawDimensionLine(SKPoint from, SKPoint to, bool horizontal)
        {
            canvas.DrawLine(from, to, dimPaint);
            var tickLen = 6f;
            if (horizontal)
            {
                canvas.DrawLine(
                    new SKPoint(from.X, from.Y - tickLen),
                    new SKPoint(from.X, from.Y + tickLen), dimPaint);
                canvas.DrawLine(
                    new SKPoint(to.X, to.Y - tickLen),
                    new SKPoint(to.X, to.Y + tickLen), dimPaint);
            }
            else
            {
                canvas.DrawLine(
                    new SKPoint(from.X - tickLen, from.Y),
                    new SKPoint(from.X + tickLen, from.Y), dimPaint);
                canvas.DrawLine(
                    new SKPoint(to.X - tickLen, to.Y),
                    new SKPoint(to.X + tickLen, to.Y), dimPaint);
            }
        }

        // Larghezza sotto
        {
            var y = offsetY + 30f;
            var x1 = offsetX;
            var x2 = offsetX + W * scale;
            DrawDimensionLine(new SKPoint(x1, y), new SKPoint(x2, y), true);
            var label = widthMm.ToString("0.#", ci);
            var textW = font.MeasureText(label);
            canvas.DrawText(label, (x1 + x2) / 2f - textW / 2f, y + 20f, font, textPaint);
        }

        // Altezza sinistra
        {
            var x = offsetX - 30f;
            var y1 = offsetY;
            var y2 = offsetY - HL * scale;
            DrawDimensionLine(new SKPoint(x, y1), new SKPoint(x, y2), false);
            var label = heightLeftMm.ToString("0.#", ci);
            var textW = font.MeasureText(label);
            canvas.DrawText(label, x - textW - 6f, (y1 + y2) / 2f + 7f, font, textPaint);
        }

        // Altezza destra
        {
            var x = offsetX + W * scale + 30f;
            var y1 = offsetY;
            var y2 = offsetY - HR * scale;
            DrawDimensionLine(new SKPoint(x, y1), new SKPoint(x, y2), false);
            var label = heightRightMm.ToString("0.#", ci);
            var textW = font.MeasureText(label);
            canvas.DrawText(label, x + 6f, (y1 + y2) / 2f + 7f, font, textPaint);
        }

        // Se arco: testo R {R} vicino al centro del lato alto, sotto la curva
        if (R is not null)
        {
            var midTop = new SKPoint(W / 2f, (HL + HR) / 2f);
            var pixMidTop = ToPixel(midTop);
            var rLabel = $"R {radiusMm!.Value.ToString("0.#", ci)}";
            var rTextW = font.MeasureText(rLabel);
            canvas.DrawText(rLabel, pixMidTop.X - rTextW / 2f, pixMidTop.Y + 52f, font, textPaint);

            // Quota verticale tratteggiata per Hmax se supera di più di 1 mm sia HL sia HR
            if (hMax > HL + 1f && hMax > HR + 1f)
            {
                var hMaxX = offsetX + W * scale + 60f;
                var hMaxY1 = offsetY;
                var hMaxY2 = offsetY - hMax * scale;

                // Linea tratteggiata
                using var dashPaint = new SKPaint
                {
                    Color = new SKColor(0x44, 0x44, 0x44),
                    Style = SKPaintStyle.Stroke,
                    StrokeWidth = 1f,
                    IsAntialias = true,
                    PathEffect = SKPathEffect.CreateDash([4f, 4f], 0)
                };
                canvas.DrawLine(new SKPoint(hMaxX, hMaxY1), new SKPoint(hMaxX, hMaxY2), dashPaint);

                // Trattini alle estremità
                canvas.DrawLine(
                    new SKPoint(hMaxX - 6f, hMaxY1),
                    new SKPoint(hMaxX + 6f, hMaxY1), dimPaint);
                canvas.DrawLine(
                    new SKPoint(hMaxX - 6f, hMaxY2),
                    new SKPoint(hMaxX + 6f, hMaxY2), dimPaint);

                var hMaxLabel = hMax.ToString("0.#", ci);
                var hMaxTextW = font.MeasureText(hMaxLabel);
                canvas.DrawText(hMaxLabel, hMaxX + 8f, (hMaxY1 + hMaxY2) / 2f + 7f, font, textPaint);
            }
        }

        // --- Esporta PNG ---
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
