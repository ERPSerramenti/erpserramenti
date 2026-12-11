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
    /// Renderizza la finestra in un'immagine PNG.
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
        // Finestra inclinata: a sinistra serve spazio per la quota dell'altezza sinistra
        float left = geo.Top is null ? margin : 110f;
        float areaW = widthPx - left - quoteMargin;
        float areaH = heightPx - margin - quoteMargin;
        float scale = Math.Min(areaW / (float)geo.WidthMm, areaH / (float)geo.HeightMm);

        SKRect ToPx(GeoRect r) => new(
            left + (float)r.X * scale,
            margin + (float)r.Y * scale,
            left + (float)(r.X + r.Width) * scale,
            margin + (float)(r.Y + r.Height) * scale);

        SKPoint[] ToPts(GeoRect r) =>
        [
            new(left + (float)r.X * scale, margin + (float)(r.Y + r.Height) * scale),
            new(left + (float)(r.X + r.Width) * scale, margin + (float)(r.Y + r.Height) * scale),
            new(left + (float)(r.X + r.Width) * scale, margin + (float)(r.IsSlanted ? r.TopRightY!.Value : r.Y) * scale),
            new(left + (float)r.X * scale, margin + (float)(r.IsSlanted ? r.TopLeftY!.Value : r.Y) * scale)
        ];

        /// <summary>
        /// Costruisce un percorso SkiaSharp per un GeoRect, con il lato alto
        /// rettilineo o curvo (arco) tramite i punti restituiti da TopEdgePoints.
        /// </summary>
        SKPath ToPath(GeoRect r)
        {
            var pts  = ToPts(r);
            var path = new SKPath();
            path.MoveTo(pts[0]);
            path.LineTo(pts[1]);
            foreach (var (x, y) in r.TopEdgePoints())
                path.LineTo(new SKPoint(left + (float)x * scale, margin + (float)y * scale));
            path.Close();
            return path;
        }

        var paint = new SKPaint { IsAntialias = true };

        // ── Telaio ──────────────────────────────────────────────────────────────
        var outerMm = geo.Top?.Slant(new GeoRect(0, 0, geo.WidthMm, geo.HeightMm))
                      ?? new GeoRect(0, 0, geo.WidthMm, geo.HeightMm);
        var innerMm = Inner(outerMm, geo.FrameFaceMm, geo.Top);
        var frameOuter = ToPx(outerMm);
        var frameInner = ToPx(innerMm);

        using (var fillPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0xD9, 0xD9, 0xD9), Style = SKPaintStyle.Fill })
        using (var borderPaint = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 3f })
        {
            using var outerPath = ToPath(outerMm);
            using var innerPath = ToPath(innerMm);
            canvas.DrawPath(outerPath, fillPaint);
            canvas.DrawPath(outerPath, borderPaint);
            canvas.DrawPath(innerPath, borderPaint);
            DrawCornerJointsPoly(canvas, borderPaint, ToPts(outerMm), ToPts(innerMm), geo.FrameCornerJoint, geo.Top != null);
        }

        // ── Piantoni / traversi ──────────────────────────────────────────────────
        using (var divFill = new SKPaint { IsAntialias = true, Color = new SKColor(0xCF, 0xCF, 0xCF), Style = SKPaintStyle.Fill })
        using (var divBorder = new SKPaint { IsAntialias = true, Color = new SKColor(0x3A, 0x3A, 0x3A), Style = SKPaintStyle.Stroke, StrokeWidth = 2f })
        {
            foreach (var div in geo.Dividers)
            {
                using var path = ToPath(div.Rect);
                canvas.DrawPath(path, divFill);
                canvas.DrawPath(path, divBorder);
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
                using var path = ToPath(fg.Rect);
                canvas.DrawPath(path, glassFill);
                canvas.DrawPath(path, glassBorder);
                if (r.Width > 40f)
                    canvas.DrawText("F", r.MidX, r.MidY, SKTextAlign.Center, fixedFont, fixedTextPaint);
            }
        }

        // ── Ante ─────────────────────────────────────────────────────────────────
        var orderedSashes = geo.Sashes.OrderBy(s => s.IsOverlapping).ToList();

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
                var sashInnerMm = Inner(sash.Rect, sashFaceMm, geo.Top);
                var glassRect = ToPx(sashInnerMm);

                using var sashPath = ToPath(sash.Rect);
                using var sashInnerPath = ToPath(sashInnerMm);
                canvas.DrawPath(sashPath, sashFill);
                canvas.DrawPath(sashPath, sashBorder);
                DrawCornerJointsPoly(canvas, sashBorder, ToPts(sash.Rect), ToPts(sashInnerMm), geo.SashCornerJoint, sash.Rect.IsSlanted);

                if (sash.Dividers.Count > 0)
                {
                    // Anta divisa: un vetro per luce e i piantoni/traversi dell'anta
                    foreach (var light in sash.Lights)
                    {
                        using var path = ToPath(light);
                        canvas.DrawPath(path, sashGlassFill);
                        canvas.DrawPath(path, sashGlassBorder);
                    }
                    foreach (var d in sash.Dividers)
                    {
                        using var path = ToPath(d.Rect);
                        canvas.DrawPath(path, sashFill);
                        canvas.DrawPath(path, sashGlassBorder);
                    }
                }
                else
                {
                    canvas.DrawPath(sashInnerPath, sashGlassFill);
                    canvas.DrawPath(sashInnerPath, sashGlassBorder);
                }

                // Simbolo di apertura
                canvas.Save();
                canvas.ClipPath(sashInnerPath, antialias: true);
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
                canvas.Restore();

                // Maniglia
                if (sash.HasHandle && sash.HandleSide.HasValue)
                    DrawHandle(canvas, sashRect, glassRect, sash.HandleSide.Value, handleHeightMm, scale, dashPaint);

                // Numero anta
                float labelTop = sashInnerMm.IsSlanted ? ToPts(sashInnerMm)[3].Y : glassRect.Top;
                canvas.DrawText(sash.Index.ToString(), glassRect.Left + 4f, labelTop + 14f + (sashInnerMm.IsSlanted ? 12f : 0f), SKTextAlign.Left, indexFont, indexPaint);
            }
        }

        // ── Quote ────────────────────────────────────────────────────────────────
        DrawDimensions(canvas, frameOuter, geo, scale);

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>
    /// Calcola il rettangolo interno ad un dato rettangolo, applicando l'inclinazione superiore se presente.
    /// </summary>
    // Quota a destra: per l'arco l'altezza in chiave, per l'inclinata l'altezza destra
    private static decimal RightDimMm(TopShape top) => top is ArchedTop ? top.BoxHeightMm : top.HeightRightMm;

    private static GeoRect Inner(GeoRect r, decimal face, TopShape? top)
    {
        var inner = new GeoRect(r.X + face, r.Y + face, r.Width - 2 * face, r.Height - 2 * face);
        if (top != null && r.IsSlanted)
            inner = top.Slant(inner);
        return inner;
    }

    /// <summary>
    /// Disegna le giunzioni d'angolo per un telaio o anta poligonale.
    /// </summary>
    private static void DrawCornerJointsPoly(SKCanvas canvas, SKPaint paint, SKPoint[] outer, SKPoint[] inner, CornerJoint joint, bool slanted)
    {
        // Indici: 0=BL, 1=BR, 2=TR, 3=TL
        for (int i = 0; i < 4; i++)
        {
            if (slanted && (i == 2 || i == 3))
            {
                canvas.DrawLine(outer[i], inner[i], paint);
            }
            else
            {
                switch (joint)
                {
                    case CornerJoint.Miter45:
                        canvas.DrawLine(outer[i], inner[i], paint);
                        break;
                    case CornerJoint.Butt90VerticalThrough:
                        canvas.DrawLine(
                            new SKPoint(inner[i].X, outer[i].Y),
                            inner[i], paint);
                        break;
                    case CornerJoint.Butt90HorizontalThrough:
                        canvas.DrawLine(
                            new SKPoint(outer[i].X, inner[i].Y),
                            inner[i], paint);
                        break;
                }
            }
        }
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

        if (geo.Top == null)
        {
            // Altezza (rettangolare)
            float dimX = frameOuter.Right + 25f;
            canvas.DrawLine(dimX, frameOuter.Top, dimX, frameOuter.Bottom, linePaint);
            canvas.DrawLine(dimX - 8f, frameOuter.Top, dimX + 8f, frameOuter.Top, linePaint);
            canvas.DrawLine(dimX - 8f, frameOuter.Bottom, dimX + 8f, frameOuter.Bottom, linePaint);
            canvas.DrawText(((int)geo.HeightMm).ToString("0"), dimX + 12f, frameOuter.MidY + 10f, SKTextAlign.Left, font, textPaint);
        }
        else
        {
            // Altezza destra (dal punto alto destro al fondo)
            float topRightY = frameOuter.Top + (float)(geo.HeightMm - RightDimMm(geo.Top)) * scale;
            float dimXRight = frameOuter.Right + 25f;
            canvas.DrawLine(dimXRight, topRightY, dimXRight, frameOuter.Bottom, linePaint);
            canvas.DrawLine(dimXRight - 8f, topRightY, dimXRight + 8f, topRightY, linePaint);
            canvas.DrawLine(dimXRight - 8f, frameOuter.Bottom, dimXRight + 8f, frameOuter.Bottom, linePaint);
            float midYRight = (topRightY + frameOuter.Bottom) / 2f;
            canvas.DrawText(((int)RightDimMm(geo.Top)).ToString("0"), dimXRight + 12f, midYRight + 10f, SKTextAlign.Left, font, textPaint);

            // Altezza sinistra (dal punto alto sinistro al fondo)
            float topLeftY = frameOuter.Top + (float)(geo.HeightMm - geo.Top.HeightLeftMm) * scale;
            float dimXLeft = frameOuter.Left - 25f;
            canvas.DrawLine(dimXLeft, topLeftY, dimXLeft, frameOuter.Bottom, linePaint);
            canvas.DrawLine(dimXLeft - 8f, topLeftY, dimXLeft + 8f, topLeftY, linePaint);
            canvas.DrawLine(dimXLeft - 8f, frameOuter.Bottom, dimXLeft + 8f, frameOuter.Bottom, linePaint);
            float midYLeft = (topLeftY + frameOuter.Bottom) / 2f;
            canvas.DrawText(((int)geo.Top.HeightLeftMm).ToString("0"), dimXLeft - 12f, midYLeft + 10f, SKTextAlign.Right, font, textPaint);
        }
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

}
