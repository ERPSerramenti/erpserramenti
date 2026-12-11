using System.Globalization;
using ErpSerramenti.Calc.Cutting;
using SkiaSharp;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderizza lo schema di taglio di una barra di profilo come immagine PNG.
/// </summary>
public static class BarDiagramPngRenderer
{
    private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

    /// <summary>
    /// Genera un'immagine PNG dello schema di taglio della barra specificata.
    /// </summary>
    /// <param name="bar">La barra ottimizzata da rappresentare.</param>
    /// <param name="settings">Le impostazioni di taglio (lama, sfrido iniziale, sfrido minimo riutilizzabile).</param>
    /// <param name="widthPx">Larghezza dell'immagine in pixel.</param>
    /// <param name="heightPx">Altezza dell'immagine in pixel.</param>
    /// <returns>Byte dell'immagine PNG.</returns>
    public static byte[] Render(OptimizedBar bar, CuttingSettings settings, int widthPx, int heightPx)
    {
        using var bitmap = new SKBitmap(widthPx, heightPx);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        var paint = new SKPaint { IsAntialias = true };

        float margin = 2f;
        float barX = margin;
        float barY = 4f;
        float barW = widthPx - 4f;
        float barH = heightPx - 8f;
        float barRight = barX + barW;
        float barBottom = barY + barH;

        float scale = (float)(barW / (double)bar.BarLengthMm);

        // Sfondo barra
        using (var bgPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(0xF2, 0xF2, 0xF2) })
        using (var borderPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = new SKColor(0x9A, 0x9A, 0x9A), StrokeWidth = 1f })
        {
            var rect = new SKRect(barX, barY, barRight, barBottom);
            canvas.DrawRect(rect, bgPaint);
            canvas.DrawRect(rect, borderPaint);
        }

        // Intestatura iniziale
        float headTrimEnd = barX + (float)settings.HeadTrimMm * scale;
        if (headTrimEnd > barX)
        {
            using var headPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(0xBD, 0xBD, 0xBD) };
            canvas.DrawRect(new SKRect(barX, barY, headTrimEnd, barBottom), headPaint);
        }

        // Pezzi
        var pieces = bar.Pieces;
        for (int i = 0; i < pieces.Count; i++)
        {
            var placed = pieces[i];
            float x0 = barX + (float)placed.StartMm * scale;
            float x1 = barX + (float)(placed.StartMm + placed.Piece.LengthMm) * scale;
            float pieceW = x1 - x0;

            if (pieceW <= 0) continue;

            bool even = i % 2 == 0;
            float d = Math.Min(barH, pieceW / 3f);

            using var fillPaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Fill,
                Color = even ? new SKColor(0xCF, 0xE3, 0xF5) : new SKColor(0xE3, 0xEE, 0xF8)
            };
            using var strokePaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                Color = new SKColor(0x2B, 0x5A, 0x86),
                StrokeWidth = 1.2f
            };

            using var path = new SKPath();
            // Estremità a 90°: lato dritto
            float dStart = placed.Piece.AngleStart >= 90m ? 0f : d;
            float dEnd = placed.Piece.AngleEnd >= 90m ? 0f : d;

            if (even)
            {
                // Base lunga in basso: trapezio con estremità oblique a 45°
                path.MoveTo(x0, barBottom);
                path.LineTo(x0 + dStart, barY);
                path.LineTo(x1 - dEnd, barY);
                path.LineTo(x1, barBottom);
            }
            else
            {
                // Base lunga in alto: trapezio invertito
                path.MoveTo(x0, barY);
                path.LineTo(x0 + dStart, barBottom);
                path.LineTo(x1 - dEnd, barBottom);
                path.LineTo(x1, barY);
            }

            path.Close();
            canvas.DrawPath(path, fillPaint);
            canvas.DrawPath(path, strokePaint);

            // Testo nel pezzo
            DrawPieceText(canvas, placed.Piece, x0, x1, barY, barH, pieceW);
        }

        // Sfrido finale
        DrawOffcut(canvas, bar, settings, pieces, barX, barY, barRight, barBottom, scale);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static void DrawPieceText(SKCanvas canvas, CutPiece piece, float x0, float x1, float barY, float barH, float pieceW)
    {
        float centerX = (x0 + x1) / 2f;
        float centerY = barY + barH / 2f;

        float fontSize = Math.Min(barH * 0.42f, 26f);
        using var font = new SKFont(SKTypeface.Default, fontSize);
        using var textPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x1E, 0x1E, 0x1E) };

        string lengthText = piece.LengthMm.ToString("0.#", Italian);
        float textWidth = font.MeasureText(lengthText);

        if (pieceW < textWidth)
            return;

        canvas.DrawText(lengthText, centerX, centerY, SKTextAlign.Center, font, textPaint);

        // Label sotto se c'è spazio
        if (pieceW > textWidth * 4f && !string.IsNullOrEmpty(piece.Label))
        {
            float labelSize = fontSize * 0.7f;
            using var labelFont = new SKFont(SKTypeface.Default, labelSize);
            using var labelPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x55, 0x55, 0x55) };

            float labelWidth = labelFont.MeasureText(piece.Label);
            if (labelWidth <= pieceW)
            {
                float labelY = centerY + fontSize * 0.6f;
                canvas.DrawText(piece.Label, centerX, labelY, SKTextAlign.Center, labelFont, labelPaint);
            }
        }
    }

    private static void DrawOffcut(SKCanvas canvas, OptimizedBar bar, CuttingSettings settings,
        IReadOnlyList<PlacedPiece> pieces, float barX, float barY, float barRight, float barBottom, float scale)
    {
        if (pieces.Count == 0) return;

        var lastPiece = pieces[^1];
        float offcutStart = barX + (float)(lastPiece.StartMm + lastPiece.Piece.LengthMm + settings.BladeKerfMm) * scale;
        float offcutW = barRight - offcutStart;

        if (offcutW <= 0) return;

        var offcutRect = new SKRect(offcutStart, barY, barRight, barBottom);

        if (bar.OffcutReusable)
        {
            using var fillPaint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Fill, Color = new SKColor(0xD8, 0xF0, 0xD2) };
            canvas.DrawRect(offcutRect, fillPaint);

            string text = $"riutilizzabile {bar.OffcutMm.ToString("0", Italian)}";
            float fontSize = Math.Min((barBottom - barY) * 0.35f, 18f);
            using var font = new SKFont(SKTypeface.Default, fontSize);
            using var textPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x2E, 0x7D, 0x32) };

            float textW = font.MeasureText(text);
            if (textW <= offcutW)
            {
                float cx = offcutStart + offcutW / 2f;
                float cy = barY + (barBottom - barY) / 2f;
                canvas.DrawText(text, cx, cy, SKTextAlign.Center, font, textPaint);
            }
        }
        else
        {
            // Trattteggio diagonale grigio
            canvas.Save();
            canvas.ClipRect(offcutRect);

            using var linePaint = new SKPaint
            {
                IsAntialias = true,
                Style = SKPaintStyle.Stroke,
                Color = new SKColor(0xBB, 0xBB, 0xBB),
                StrokeWidth = 1f
            };

            float spacing = 8f;
            float totalH = barBottom - barY;
            for (float offset = -totalH; offset < offcutW + totalH; offset += spacing)
            {
                canvas.DrawLine(offcutStart + offset, barBottom, offcutStart + offset + totalH, barY, linePaint);
            }

            canvas.Restore();

            // Testo sfrido
            string text = $"sfrido {bar.OffcutMm.ToString("0", Italian)}";
            float fontSize = Math.Min((barBottom - barY) * 0.35f, 18f);
            using var font = new SKFont(SKTypeface.Default, fontSize);
            using var textPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x77, 0x77, 0x77) };

            float textW = font.MeasureText(text);
            if (textW <= offcutW)
            {
                float cx = offcutStart + offcutW / 2f;
                float cy = barY + (barBottom - barY) / 2f;
                canvas.DrawText(text, cx, cy, SKTextAlign.Center, font, textPaint);
            }
        }
    }
}
