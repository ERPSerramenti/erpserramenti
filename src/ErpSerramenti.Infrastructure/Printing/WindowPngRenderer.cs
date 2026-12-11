using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Technical;
using SkiaSharp;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Renderizza il prospetto di un serramento come immagine PNG per la stampa.
/// </summary>
public static class WindowPngRenderer
{
    /// <summary>
    /// Disegna il prospetto interno del serramento e restituisce un PNG.
    /// </summary>
    /// <param name="geo">Geometria della finestra in millimetri.</param>
    /// <param name="sashFaceMm">Larghezza del profilo anta in mm.</param>
    /// <param name="handleHeightMm">Altezza maniglia dal bordo inferiore anta in mm (opzionale).</param>
    /// <param name="widthPx">Larghezza dell'immagine in pixel.</param>
    /// <param name="heightPx">Altezza dell'immagine in pixel.</param>
    /// <returns>Byte dell'immagine PNG.</returns>
    public static byte[] Render(
        WindowGeometry geo,
        decimal sashFaceMm,
        decimal? handleHeightMm,
        int widthPx,
        int heightPx)
    {
        using var bitmap = new SKBitmap(widthPx, heightPx);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        const float margin = 10f;
        const float quoteMargin = 115f;
        float areaW = widthPx - margin - quoteMargin;
        float areaH = heightPx - margin - quoteMargin;
        float scale = Math.Min(areaW / (float)geo.WidthMm, areaH / (float)geo.HeightMm);

        SKRect ToPx(GeoRect r) => new(
            margin + (float)r.X * scale,
            margin + (float)r.Y * scale,
            margin + (float)(r.X + r.Width) * scale,
            margin + (float)(r.Y + r.Height) * scale);

        var paint = new SKPaint { IsAntialias = true };

        // ── Telaio ──────────────────────────────────────────────────────────────
        var frameOuter = new SKRect(margin, margin, margin + (float)geo.WidthMm * scale, margin + (float)geo.HeightMm * scale);
        float frameFacePx = (float)geo.FrameFaceMm * scale;
        var frameInner = new SKRect(
            frameOuter.Left + frameFacePx, frameOuter.Top + frameFacePx,
            frameOuter.Right - frameFacePx, frameOuter.Bottom - frameFacePx);

        using (var fillPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0xD9, 0xD9, 0xD9), Style = SKPaintStyle.Fill })
        using (var borderPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 3f })
        {
            canvas.DrawRect(frameOuter, fillPaint);
            canvas.DrawRect(frameOuter, borderPaint);
            canvas.DrawRect(frameInner, borderPaint);
            DrawCornerJoints(canvas, borderPaint, frameOuter, frameInner, geo.FrameCornerJoint);
        }

        // ── Piantoni / traversi ──────────────────────────────────────────────────
        using (var divFill = new SKPaint { IsAntialias = true, Color = new SKColor(0xCF, 0xCF, 0xCF), Style = SKPaintStyle.Fill })
        using (var divBorder = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 2f })
        {
            foreach (var div in geo.Dividers)
            {
                var r = ToPx(div.Rect);
                canvas.DrawRect(r, divFill);
                canvas.DrawRect(r, divBorder);
            }
        }

        // ── Vetri fissi ──────────────────────────────────────────────────────────
        using (var glassFill = new SKPaint { IsAntialias = true, Color = new SKColor(0xDC, 0xEF, 0xFA), Style = SKPaintStyle.Fill })
        using (var glassBorder = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 2f })
        using (var fixedFont = new SKFont(SKTypeface.Default, 28f))
        using (var fixedTextPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x88, 0x88, 0x88) })
        {
            foreach (var fg in geo.FixedGlasses)
            {
                var r = ToPx(fg.Rect);
                canvas.DrawRect(r, glassFill);
                canvas.DrawRect(r, glassBorder);
                if (r.Width > 40f)
                    canvas.DrawText("F", r.MidX, r.MidY, SKTextAlign.Center, fixedFont, fixedTextPaint);
            }
        }

        // ── Ante ─────────────────────────────────────────────────────────────────
        var orderedSashes = geo.Sashes.OrderBy(s => s.IsOverlapping).ToList();
        float sashFacePx = (float)sashFaceMm * scale;

        using (var sashFill = new SKPaint { IsAntialias = true, Color = new SKColor(0xED, 0xED, 0xED), Style = SKPaintStyle.Fill })
        using (var sashBorder = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 3f })
        using (var sashGlassFill = new SKPaint { IsAntialias = true, Color = new SKColor(0xDC, 0xEF, 0xFA), Style = SKPaintStyle.Fill })
        using (var sashGlassBorder = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 2f })
        using (var dashPaint = new SKPaint
                   {
                       IsAntialias = true,
                       Color = new SKColor(0x2B, 0x2B, 0x2B),
                       Style = SKPaintStyle.Stroke,
                       StrokeWidth = 2f,
                       PathEffect = SKPathEffect.CreateDash([12f, 8f], 0f)
                   })
        using (var indexFont = new SKFont(SKTypeface.Default, 22f))
        using (var indexPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x55, 0x55, 0x55) })
        {
            foreach (var sash in orderedSashes)
            {
                var sashRect = ToPx(sash.Rect);
                var glassRect = new SKRect(
                    sashRect.Left + sashFacePx, sashRect.Top + sashFacePx,
                    sashRect.Right - sashFacePx, sashRect.Bottom - sashFacePx);

                canvas.DrawRect(sashRect, sashFill);
                canvas.DrawRect(sashRect, sashBorder);
                DrawCornerJoints(canvas, sashBorder, sashRect, glassRect, geo.SashCornerJoint);
                if (sash.Dividers.Count > 0)
                {
                    // Anta divisa: un vetro per luce e i piantoni/traversi dell'anta
                    foreach (var light in sash.Lights)
                    {
                        var lr = ToPx(light);
                        canvas.DrawRect(lr, sashGlassFill);
                        canvas.DrawRect(lr, sashGlassBorder);
                    }
                    foreach (var d in sash.Dividers)
                    {
                        var dr = ToPx(d.Rect);
                        canvas.DrawRect(dr, sashFill);
                        canvas.DrawRect(dr, sashGlassBorder);
                    }
                }
                else
                {
                    canvas.DrawRect(glassRect, sashGlassFill);
                    canvas.DrawRect(glassRect, sashGlassBorder);
                }

                // Simbolo di apertura
                switch (sash.Movement)
                {
                    case OpeningMovement.Casement:
                        DrawTriangle(canvas, glassRect, sash.HingeSide, dashPaint);
                        break;
                    case OpeningMovement.TiltTurn:
                        DrawTriangle(canvas, glassRect, sash.HingeSide, dashPaint);
                        DrawTriangle(canvas, glassRect, SashSide.Bottom, dashPaint);
                        break;
                    case OpeningMovement.Tilt:
                        DrawTriangle(canvas, glassRect, sash.HingeSide, dashPaint);
                        break;
                    case OpeningMovement.Pivot:
                        DrawPivotSymbol(canvas, glassRect, sash.HingeSide, dashPaint);
                        break;
                    case OpeningMovement.Sliding:
                    case OpeningMovement.LiftSliding:
                        DrawSlidingArrow(canvas, glassRect, sash.HingeSide, dashPaint);
                        break;
                    case OpeningMovement.Fixed:
                        using (var fixedSashFont = new SKFont(SKTypeface.Default, 28f))
                        using (var fixedSashPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x88, 0x88, 0x88) })
                            if (glassRect.Width > 40f)
                                canvas.DrawText("F", glassRect.MidX, glassRect.MidY, SKTextAlign.Center, fixedSashFont, fixedSashPaint);
                        break;
                }

                // Maniglia
                if (sash.HasHandle && sash.HandleSide.HasValue)
                    DrawHandle(canvas, sashRect, glassRect, sash.HandleSide.Value, handleHeightMm, scale, dashPaint);

                // Numero anta
                canvas.DrawText(sash.Index.ToString(), glassRect.Left + 4f, glassRect.Top + 14f, SKTextAlign.Left, indexFont, indexPaint);
            }
        }

        // ── Quote ────────────────────────────────────────────────────────────────
        DrawDimensions(canvas, frameOuter, geo, scale);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>
    /// Disegna le quote di larghezza e altezza sotto e a destra del telaio.
    /// </summary>
    private static void DrawDimensions(SKCanvas canvas, SKRect frameOuter, WindowGeometry geo, float scale)
    {
        using var linePaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x8A, 0x8A, 0x8A), Style = SKPaintStyle.Stroke, StrokeWidth = 2f };
        using var font = new SKFont(SKTypeface.Default, 30f);
        using var textPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x55, 0x55, 0x55) };

        // Larghezza
        float dimY = frameOuter.Bottom + 25f;
        canvas.DrawLine(frameOuter.Left, dimY, frameOuter.Right, dimY, linePaint);
        canvas.DrawLine(frameOuter.Left, dimY - 8f, frameOuter.Left, dimY + 8f, linePaint);
        canvas.DrawLine(frameOuter.Right, dimY - 8f, frameOuter.Right, dimY + 8f, linePaint);
        canvas.DrawText(((int)geo.WidthMm).ToString("0"), frameOuter.MidX, dimY + 36f, SKTextAlign.Center, font, textPaint);

        // Altezza
        float dimX = frameOuter.Right + 25f;
        canvas.DrawLine(dimX, frameOuter.Top, dimX, frameOuter.Bottom, linePaint);
        canvas.DrawLine(dimX - 8f, frameOuter.Top, dimX + 8f, frameOuter.Top, linePaint);
        canvas.DrawLine(dimX - 8f, frameOuter.Bottom, dimX + 8f, frameOuter.Bottom, linePaint);
        canvas.DrawText(((int)geo.HeightMm).ToString("0"), dimX + 12f, frameOuter.MidY + 10f, SKTextAlign.Left, font, textPaint);
    }

    /// <summary>
    /// Disegna un triangolo tratteggiato con vertice nel lato opposto alle cerniere.
    /// </summary>
    private static void DrawTriangle(SKCanvas canvas, SKRect glass, SashSide hinge, SKPaint paint)
    {
        var (p1, p2, apex) = hinge switch
        {
            SashSide.Left => (
                new SKPoint(glass.Left, glass.Top),
                new SKPoint(glass.Left, glass.Bottom),
                new SKPoint(glass.Right, glass.MidY)),
            SashSide.Right => (
                new SKPoint(glass.Right, glass.Top),
                new SKPoint(glass.Right, glass.Bottom),
                new SKPoint(glass.Left, glass.MidY)),
            SashSide.Top => (
                new SKPoint(glass.Left, glass.Top),
                new SKPoint(glass.Right, glass.Top),
                new SKPoint(glass.MidX, glass.Bottom)),
            SashSide.Bottom => (
                new SKPoint(glass.Left, glass.Bottom),
                new SKPoint(glass.Right, glass.Bottom),
                new SKPoint(glass.MidX, glass.Top)),
            _ => (SKPoint.Empty, SKPoint.Empty, SKPoint.Empty)
        };

        using var path = new SKPath();
        path.MoveTo(p1);
        path.LineTo(apex);
        path.MoveTo(p2);
        path.LineTo(apex);
        canvas.DrawPath(path, paint);
    }

    /// <summary>
    /// Disegna il simbolo Pivot: linea orizzontale al centro + triangolo sul lato cerniera.
    /// </summary>
    private static void DrawPivotSymbol(SKCanvas canvas, SKRect glass, SashSide hinge, SKPaint paint)
    {
        // Linea orizzontale al centro del vetro
        canvas.DrawLine(glass.Left, glass.MidY, glass.Right, glass.MidY, paint);
        // Triangolo con vertice sul lato opposto alle cerniere
        DrawTriangle(canvas, glass, hinge, paint);
    }

    /// <summary>
    /// Disegna una freccia orizzontale tratteggiata per ante scorrevoli.
    /// </summary>
    private static void DrawSlidingArrow(SKCanvas canvas, SKRect glass, SashSide hinge, SKPaint paint)
    {
        float arrowLen = glass.Width / 2f;
        float midY = glass.MidY;
        float startX = glass.MidX - arrowLen / 2f;
        float endX = glass.MidX + arrowLen / 2f;

        // Direzione: verso il lato maniglia (opposto alle cerniere)
        if (hinge == SashSide.Left)
        {
            // Maniglia a destra: freccia verso destra
            canvas.DrawLine(startX, midY, endX, midY, paint);
            canvas.DrawLine(endX, midY, endX - 8f, midY - 5f, paint);
            canvas.DrawLine(endX, midY, endX - 8f, midY + 5f, paint);
        }
        else
        {
            // Maniglia a sinistra: freccia verso sinistra
            canvas.DrawLine(startX, midY, endX, midY, paint);
            canvas.DrawLine(startX, midY, startX + 8f, midY - 5f, paint);
            canvas.DrawLine(startX, midY, startX + 8f, midY + 5f, paint);
        }
    }

    /// <summary>
    /// Disegna la maniglia come rettangolo pieno sul profilo anta.
    /// </summary>
    private static void DrawHandle(
        SKCanvas canvas,
        SKRect sashRect,
        SKRect glassRect,
        SashSide handleSide,
        decimal? handleHeightMm,
        float scale,
        SKPaint _)
    {
        using var handlePaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Fill };

        const float handleW = 9f;
        const float handleH = 40f;

        switch (handleSide)
        {
            case SashSide.Left:
            {
                float cx = (sashRect.Left + glassRect.Left) / 2f;
                float cy = GetHandleCenterY(sashRect, glassRect, handleHeightMm, scale);
                canvas.DrawRect(new SKRect(cx - handleW / 2f, cy - handleH / 2f, cx + handleW / 2f, cy + handleH / 2f), handlePaint);
                break;
            }
            case SashSide.Right:
            {
                float cx = (sashRect.Right + glassRect.Right) / 2f;
                float cy = GetHandleCenterY(sashRect, glassRect, handleHeightMm, scale);
                canvas.DrawRect(new SKRect(cx - handleW / 2f, cy - handleH / 2f, cx + handleW / 2f, cy + handleH / 2f), handlePaint);
                break;
            }
            case SashSide.Top:
            {
                float cy = (sashRect.Top + glassRect.Top) / 2f;
                float cx = glassRect.MidX;
                canvas.DrawRect(new SKRect(cx - handleH / 2f, cy - handleW / 2f, cx + handleH / 2f, cy + handleW / 2f), handlePaint);
                break;
            }
            case SashSide.Bottom:
            {
                float cy = (sashRect.Bottom + glassRect.Bottom) / 2f;
                float cx = glassRect.MidX;
                canvas.DrawRect(new SKRect(cx - handleH / 2f, cy - handleW / 2f, cx + handleH / 2f, cy + handleW / 2f), handlePaint);
                break;
            }
        }
    }

    /// <summary>
    /// Calcola il centro verticale della maniglia per i lati Left/Right.
    /// </summary>
    private static float GetHandleCenterY(SKRect sashRect, SKRect glassRect, decimal? handleHeightMm, float scale)
    {
        if (handleHeightMm.HasValue && handleHeightMm.Value > 0m)
        {
            float cy = sashRect.Bottom - (float)handleHeightMm.Value * scale;
            return Math.Clamp(cy, glassRect.Top + 20f, glassRect.Bottom - 20f);
        }

        return sashRect.MidY;
    }

    /// <summary>
    /// Disegna le linee di giunzione degli angoli del telaio o dell'anta.
    /// </summary>
    private static void DrawCornerJoints(SKCanvas canvas, SKPaint paint, SKRect outer, SKRect inner, CornerJoint joint)
    {
        if (inner.Width <= 0 || inner.Height <= 0)
            return;

        switch (joint)
        {
            case CornerJoint.Miter45:
                canvas.DrawLine(outer.Left, outer.Top, inner.Left, inner.Top, paint);
                canvas.DrawLine(outer.Right, outer.Top, inner.Right, inner.Top, paint);
                canvas.DrawLine(outer.Left, outer.Bottom, inner.Left, inner.Bottom, paint);
                canvas.DrawLine(outer.Right, outer.Bottom, inner.Right, inner.Bottom, paint);
                break;

            case CornerJoint.Butt90VerticalThrough:
                canvas.DrawLine(inner.Left, outer.Top, inner.Left, inner.Top, paint);
                canvas.DrawLine(inner.Right, outer.Top, inner.Right, inner.Top, paint);
                canvas.DrawLine(inner.Left, inner.Bottom, inner.Left, outer.Bottom, paint);
                canvas.DrawLine(inner.Right, inner.Bottom, inner.Right, outer.Bottom, paint);
                break;

            case CornerJoint.Butt90HorizontalThrough:
                canvas.DrawLine(outer.Left, inner.Top, inner.Left, inner.Top, paint);
                canvas.DrawLine(inner.Right, inner.Top, outer.Right, inner.Top, paint);
                canvas.DrawLine(outer.Left, inner.Bottom, inner.Left, inner.Bottom, paint);
                canvas.DrawLine(inner.Right, inner.Bottom, outer.Right, inner.Bottom, paint);
                break;
        }
    }
}
