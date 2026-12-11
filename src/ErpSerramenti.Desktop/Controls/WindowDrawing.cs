using ErpSerramenti.Domain.Profiles;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.Controls;

/// <summary>
/// Controllo che disegna il prospetto di una finestra vista dall'interno.
/// Riceve la geometria già calcolata in millimetri e la proietta in pixel.
/// </summary>
public class WindowDrawing : Control
{
    private const double MarginLeft = 50;
    private const double MarginTop = 10;
    private const double MarginRight = 50;
    private const double MarginBottom = 50;

    private double _lastScale;
    private double _lastOriginX;
    private double _lastOriginY;

    /// <summary>
    /// Geometria della finestra in millimetri.
    /// </summary>
    /// <summary>Altezza maniglia in mm dal basso dell'anta (null = a metà anta).</summary>
    public static readonly StyledProperty<double?> HandleHeightMmProperty =
        AvaloniaProperty.Register<WindowDrawing, double?>(nameof(HandleHeightMm));

    /// <summary>Altezza maniglia in mm dal basso dell'anta.</summary>
    public double? HandleHeightMm { get => GetValue(HandleHeightMmProperty); set => SetValue(HandleHeightMmProperty, value); }

    public static readonly StyledProperty<WindowGeometry?> GeometryProperty =
        AvaloniaProperty.Register<WindowDrawing, WindowGeometry?>(nameof(Geometry));

    /// <summary>
    /// Percorso della zona selezionata (binding TwoWay).
    /// </summary>
    public static readonly StyledProperty<string?> SelectedZonePathProperty =
        AvaloniaProperty.Register<WindowDrawing, string?>(
            nameof(SelectedZonePath),
            defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    /// <summary>
    /// Abilita la selezione delle zone al clic.
    /// </summary>
    public static readonly StyledProperty<bool> IsZoneSelectionEnabledProperty =
        AvaloniaProperty.Register<WindowDrawing, bool>(nameof(IsZoneSelectionEnabled));

    /// <summary>
    /// Spessore in vista dell'anta in millimetri, usato solo per il disegno.
    /// </summary>
    public static readonly StyledProperty<double> SashFaceMmProperty =
        AvaloniaProperty.Register<WindowDrawing, double>(nameof(SashFaceMm), 75.0);

    /// <summary>
    /// Geometria della finestra in millimetri.
    /// </summary>
    public WindowGeometry? Geometry
    {
        get => GetValue(GeometryProperty);
        set => SetValue(GeometryProperty, value);
    }

    /// <summary>
    /// Percorso della zona selezionata.
    /// </summary>
    public string? SelectedZonePath
    {
        get => GetValue(SelectedZonePathProperty);
        set => SetValue(SelectedZonePathProperty, value);
    }

    /// <summary>
    /// Abilita la selezione delle zone al clic.
    /// </summary>
    public bool IsZoneSelectionEnabled
    {
        get => GetValue(IsZoneSelectionEnabledProperty);
        set => SetValue(IsZoneSelectionEnabledProperty, value);
    }

    /// <summary>
    /// Spessore in vista dell'anta in millimetri, usato solo per il disegno.
    /// </summary>
    public double SashFaceMm
    {
        get => GetValue(SashFaceMmProperty);
        set => SetValue(SashFaceMmProperty, value);
    }

    /// <summary>
    /// Evento sollevato quando l'utente clicca su una zona (IsZoneSelectionEnabled = true).
    /// </summary>
    public event EventHandler<string>? ZoneClicked;

    static WindowDrawing()
    {
        AffectsRender<WindowDrawing>(
            GeometryProperty,
            SelectedZonePathProperty,
            IsZoneSelectionEnabledProperty,
            SashFaceMmProperty,
            HandleHeightMmProperty);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext ctx)
    {
        base.Render(ctx);

        var geo = Geometry;
        if (geo is null || geo.WidthMm <= 0m || geo.HeightMm <= 0m)
        {
            DrawPlaceholder(ctx);
            return;
        }

        double areaW = Bounds.Width - MarginLeft - MarginRight;
        double areaH = Bounds.Height - MarginTop - MarginBottom;
        if (areaW <= 0 || areaH <= 0)
            return;

        double scale = Math.Min(areaW / (double)geo.WidthMm, areaH / (double)geo.HeightMm);
        double originX = MarginLeft + (areaW - (double)geo.WidthMm * scale) / 2.0;
        double originY = MarginTop + (areaH - (double)geo.HeightMm * scale) / 2.0;

        _lastScale = scale;
        _lastOriginX = originX;
        _lastOriginY = originY;

        var outerRect = new Rect(originX, originY, (double)geo.WidthMm * scale, (double)geo.HeightMm * scale);

        // Telaio esterno
        var frameFill = new SolidColorBrush(Color.Parse("#D9D9D9"));
        var frameBorderPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 1.2);
        var outerMm = geo.Top?.Slant(new GeoRect(0, 0, geo.WidthMm, geo.HeightMm)) ?? new GeoRect(0, 0, geo.WidthMm, geo.HeightMm);
        var innerMm = Inner(outerMm, geo.FrameFaceMm, geo.Top);
        ctx.DrawGeometry(frameFill, frameBorderPen, ToShape(outerMm));

        // Luce interna (deflate del telaio)
        {
            var innerPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 0.8);
            ctx.DrawGeometry(null, innerPen, ToShape(innerMm));
            DrawCornerJointsPoly(ctx, innerPen, ToPxPoints(outerMm), ToPxPoints(innerMm), geo.FrameCornerJoint, geo.Top is not null);
        }

        // Piantoni / traversi
        var dividerFill = new SolidColorBrush(Color.Parse("#CFCFCF"));
        var dividerPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 1.0);
        foreach (var div in geo.Dividers)
        {
            ctx.DrawGeometry(dividerFill, dividerPen, ToShape(div.Rect));
        }

        // Vetri fissi
        var glassFill = new SolidColorBrush(Color.Parse("#BFE0F5"));
        var glassPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 0.8);
        foreach (var fg in geo.FixedGlasses)
        {
            var r = ToPx(fg.Rect);
            ctx.DrawGeometry(glassFill, glassPen, ToShape(fg.Rect));
            if (r.Width > 40 && r.Height > 40)
            {
                DrawCenteredText(ctx, "F", r, 14, Color.Parse("#9A9A9A"));
            }
        }

        // Ante: prima non sovrapposte, poi sovrapposte
        var sashFill = new SolidColorBrush(Color.Parse("#E6E6E6"));
        var sashBorderPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 1.2);

        var orderedSashes = geo.Sashes
            .OrderBy(s => s.IsOverlapping ? 1 : 0)
            .ToList();

        foreach (var sash in orderedSashes)
        {
            var sashMm = sash.Rect;
            var sashInnerMm = Inner(sashMm, (decimal)SashFaceMm, geo.Top);
            var sashRect = ToPx(sashMm);
            ctx.DrawGeometry(sashFill, sashBorderPen, ToShape(sashMm));
            DrawCornerJointsPoly(ctx, new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 0.8), ToPxPoints(sashMm), ToPxPoints(sashInnerMm), geo.SashCornerJoint, sashMm.IsSlanted);

            // Vetro dell'anta (deflate di SashFaceMm)
            var glassRect = sashRect.Deflate(SashFaceMm * scale);
            if (glassRect.Width > 0 && glassRect.Height > 0)
            {
                if (sash.Dividers.Count > 0)
                {
                    // Anta divisa: un vetro per luce e i piantoni/traversi dell'anta
                    ctx.DrawGeometry(sashFill, null, ToShape(sashInnerMm));
                    foreach (var light in sash.Lights)
                        ctx.DrawGeometry(glassFill, glassPen, ToShape(light));
                    foreach (var d in sash.Dividers)
                        ctx.DrawGeometry(sashFill, glassPen, ToShape(d.Rect));
                }
                else
                {
                    ctx.DrawGeometry(glassFill, glassPen, ToShape(sashInnerMm));
                }

                // Simbolo di apertura
                var dashPen = new Pen(
                    new SolidColorBrush(Color.Parse("#2B2B2B")), 1)
                {
                    DashStyle = DashStyle.Dash
                };
                using (ctx.PushGeometryClip(ToShape(sashInnerMm)))
                {
                    DrawOpeningSymbol(ctx, sash, glassRect, dashPen);
                }

                // Maniglia
                if (sash.HasHandle && sash.HandleSide.HasValue)
                {
                    DrawHandle(ctx, sashRect, glassRect, sash.HandleSide.Value, scale);
                }

                // Numero anta
                // Con l'anta inclinata il numero va sotto il lato alto, a sinistra
            var labelTop = sashInnerMm.IsSlanted ? ToPxPoints(sashInnerMm)[3].Y : glassRect.Top;
            DrawSashIndex(ctx, new Rect(glassRect.Left, labelTop, glassRect.Width, Math.Max(0, glassRect.Bottom - labelTop)), sash.Index);
            }
        }

        // Zona selezionata
        if (!string.IsNullOrEmpty(SelectedZonePath))
        {
            var zone = geo.Zones.FirstOrDefault(z => z.Path == SelectedZonePath);
            if (zone is not null)
            {
                var zoneRect = ToPx(zone.LightRect);
                var zoneFill = new SolidColorBrush(Color.FromArgb(30, 0x3C, 0x78, 0xD8));
                var zonePen = new Pen(
                    new SolidColorBrush(Color.Parse("#3C78D8")), 2.5)
                {
                    DashStyle = DashStyle.Dash
                };
                ctx.DrawGeometry(zoneFill, zonePen, ToShape(zone.LightRect));
            }
        }

        // Quote
        DrawDimensions(ctx, geo, outerRect);
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!IsZoneSelectionEnabled || Geometry is null)
            return;

        var point = e.GetPosition(this);
        double mmX = (point.X - _lastOriginX) / _lastScale;
        double mmY = (point.Y - _lastOriginY) / _lastScale;

        if (mmX < 0 || mmY < 0)
            return;

        ZonePart? best = null;
        int bestSegments = -1;

        foreach (var zone in Geometry.Zones)
        {
            var r = zone.LightRect;
            if (mmX >= (double)r.X && mmX <= (double)(r.X + r.Width) &&
                mmY >= (double)r.Y && mmY <= (double)(r.Y + r.Height))
            {
                int segments = CountSegments(zone.Path);
                if (segments > bestSegments)
                {
                    bestSegments = segments;
                    best = zone;
                }
            }
        }

        if (best is not null)
        {
            SelectedZonePath = best.Path;
            ZoneClicked?.Invoke(this, best.Path);
            e.Handled = true;
        }
    }

    private static int CountSegments(string path)
    {
        if (string.IsNullOrEmpty(path))
            return 0;
        return path.Split('/', StringSplitOptions.RemoveEmptyEntries).Length;
    }

    private Rect ToPx(GeoRect r)
    {
        return new Rect(
            _lastOriginX + (double)r.X * _lastScale,
            _lastOriginY + (double)r.Y * _lastScale,
            (double)r.Width * _lastScale,
            (double)r.Height * _lastScale);
    }

    private void DrawPlaceholder(DrawingContext ctx)
    {
        var text = MakeText("Scegli la tipologia e imposta le misure", 13, Color.Parse("#9A9A9A"));
        var textSize = text.Width;
        double x = (Bounds.Width - textSize) / 2.0;
        double y = (Bounds.Height - text.Height) / 2.0;
        ctx.DrawText(text, new Point(x, y));
    }

    private void DrawOpeningSymbol(DrawingContext ctx, SashPart sash, Rect glass, Pen dashPen)
    {
        switch (sash.Movement)
        {
            case OpeningMovement.Casement:
                DrawOpeningTriangle(ctx, glass, sash.HingeSide, dashPen);
                break;

            case OpeningMovement.TiltTurn:
                DrawOpeningTriangle(ctx, glass, sash.HingeSide, dashPen);
                DrawOpeningTriangle(ctx, glass, SashSide.Bottom, dashPen);
                break;

            case OpeningMovement.Tilt:
                DrawOpeningTriangle(ctx, glass, sash.HingeSide, dashPen);
                break;

            case OpeningMovement.Pivot:
                // Linea orizzontale tratteggiata a metà altezza
                double midY = glass.Top + glass.Height / 2.0;
                ctx.DrawLine(dashPen, new Point(glass.Left, midY), new Point(glass.Right, midY));
                DrawOpeningTriangle(ctx, glass, sash.HingeSide, dashPen);
                break;

            case OpeningMovement.Sliding:
            case OpeningMovement.LiftSliding:
                DrawSlidingArrow(ctx, glass, sash.HingeSide);
                break;

            case OpeningMovement.Fixed:
                if (glass.Width > 40 && glass.Height > 40)
                    DrawCenteredText(ctx, "F", glass, 14, Color.Parse("#9A9A9A"));
                break;

            case OpeningMovement.Other:
                break;
        }
    }

    private static void DrawOpeningTriangle(DrawingContext ctx, Rect glass, SashSide hinge, Pen pen)
    {
        // Le linee partono dagli angoli del lato cerniere e si chiudono a punta
        // sul lato opposto (quello della maniglia).
        hinge = hinge switch
        {
            SashSide.Left => SashSide.Right,
            SashSide.Right => SashSide.Left,
            SashSide.Top => SashSide.Bottom,
            _ => SashSide.Top
        };
        Point apex;
        Point corner1;
        Point corner2;

        switch (hinge)
        {
            case SashSide.Left:
                apex = new Point(glass.Left, glass.Top + glass.Height / 2.0);
                corner1 = new Point(glass.Right, glass.Top);
                corner2 = new Point(glass.Right, glass.Bottom);
                break;
            case SashSide.Right:
                apex = new Point(glass.Right, glass.Top + glass.Height / 2.0);
                corner1 = new Point(glass.Left, glass.Top);
                corner2 = new Point(glass.Left, glass.Bottom);
                break;
            case SashSide.Top:
                apex = new Point(glass.Left + glass.Width / 2.0, glass.Top);
                corner1 = new Point(glass.Left, glass.Bottom);
                corner2 = new Point(glass.Right, glass.Bottom);
                break;
            case SashSide.Bottom:
                apex = new Point(glass.Left + glass.Width / 2.0, glass.Bottom);
                corner1 = new Point(glass.Left, glass.Top);
                corner2 = new Point(glass.Right, glass.Top);
                break;
            default:
                return;
        }

        ctx.DrawLine(pen, corner1, apex);
        ctx.DrawLine(pen, corner2, apex);
    }

    private static void DrawSlidingArrow(DrawingContext ctx, Rect glass, SashSide hingeSide)
    {
        double arrowLen = glass.Width / 2.0;
        double midY = glass.Top + glass.Height / 2.0;
        double midX = glass.Left + glass.Width / 2.0;

        bool pointLeft = hingeSide is SashSide.Left;
        double startX = pointLeft ? midX + arrowLen / 2.0 : midX - arrowLen / 2.0;
        double endX = pointLeft ? midX - arrowLen / 2.0 : midX + arrowLen / 2.0;

        var pen = new Pen(new SolidColorBrush(Color.Parse("#2B2B2B")), 1);

        // Corpo della freccia
        ctx.DrawLine(pen, new Point(startX, midY), new Point(endX, midY));

        // Punta a due tratti
        double headLen = Math.Min(arrowLen * 0.25, 10);
        double headAngle = Math.PI / 6.0; // 30 gradi
        double dx = pointLeft ? headLen * Math.Cos(headAngle) : -headLen * Math.Cos(headAngle);
        double dy = headLen * Math.Sin(headAngle);

        ctx.DrawLine(pen, new Point(endX, midY), new Point(endX + dx, midY - dy));
        ctx.DrawLine(pen, new Point(endX, midY), new Point(endX + dx, midY + dy));
    }

    /// <summary>
    /// Disegna la maniglia al centro della fascia del profilo anta.
    /// Se è nota l'altezza maniglia (dal basso dell'anta) la usa, altrimenti la mette a metà.
    /// </summary>
    private void DrawHandle(DrawingContext ctx, Rect sashRect, Rect glassRect, SashSide handleSide, double scale)
    {
        var brush = new SolidColorBrush(Color.Parse("#3A3A3A"));
        double midY = sashRect.Top + sashRect.Height / 2.0;
        if (HandleHeightMm is double h && h > 0)
            midY = Math.Clamp(sashRect.Bottom - h * scale, glassRect.Top + 9, glassRect.Bottom - 9);
        double midX = sashRect.Left + sashRect.Width / 2.0;

        switch (handleSide)
        {
            case SashSide.Left:
                ctx.DrawRectangle(brush, null, new Rect((sashRect.Left + glassRect.Left) / 2.0 - 2, midY - 9, 4, 18));
                break;
            case SashSide.Right:
                ctx.DrawRectangle(brush, null, new Rect((sashRect.Right + glassRect.Right) / 2.0 - 2, midY - 9, 4, 18));
                break;
            case SashSide.Top:
                ctx.DrawRectangle(brush, null, new Rect(midX - 9, (sashRect.Top + glassRect.Top) / 2.0 - 2, 18, 4));
                break;
            case SashSide.Bottom:
                ctx.DrawRectangle(brush, null, new Rect(midX - 9, (sashRect.Bottom + glassRect.Bottom) / 2.0 - 2, 18, 4));
                break;
        }
    }

    private static void DrawSashIndex(DrawingContext ctx, Rect glass, int index)
    {
        var text = MakeText(index.ToString(), 11, Color.Parse("#555555"));
        ctx.DrawText(text, new Point(glass.Left + 3, glass.Top + 2));
    }

    private void DrawDimensions(DrawingContext ctx, WindowGeometry geo, Rect outerRect)
    {
        var pen = new Pen(new SolidColorBrush(Color.Parse("#8A8A8A")), 1);
        var textColor = Color.Parse("#9A9A9A");

        // Quote orizzontali (larghezza) sotto il telaio
        double dimY = outerRect.Bottom + 20;
        ctx.DrawLine(pen, new Point(outerRect.Left, dimY), new Point(outerRect.Right, dimY));
        // Trattini verticali alle estremità
        ctx.DrawLine(pen, new Point(outerRect.Left, dimY - 4), new Point(outerRect.Left, dimY + 4));
        ctx.DrawLine(pen, new Point(outerRect.Right, dimY - 4), new Point(outerRect.Right, dimY + 4));

        var widthText = MakeText(((int)geo.WidthMm).ToString("0", CultureInfo.CurrentCulture), 13, textColor);
        double wtx = outerRect.Left + (outerRect.Width - widthText.Width) / 2.0;
        ctx.DrawText(widthText, new Point(wtx, dimY + 6));

        if (geo.Top is null)
        {
            // Quote verticale (altezza) a destra del telaio
            double dimX = outerRect.Right + 20;
            ctx.DrawLine(pen, new Point(dimX, outerRect.Top), new Point(dimX, outerRect.Bottom));
            // Trattini orizzontali alle estremità
            ctx.DrawLine(pen, new Point(dimX - 4, outerRect.Top), new Point(dimX + 4, outerRect.Top));
            ctx.DrawLine(pen, new Point(dimX - 4, outerRect.Bottom), new Point(dimX + 4, outerRect.Bottom));

            var heightText = MakeText(((int)geo.HeightMm).ToString("0", CultureInfo.CurrentCulture), 13, textColor);
            double hty = outerRect.Top + (outerRect.Height - heightText.Height) / 2.0;
            ctx.DrawText(heightText, new Point(dimX + 6, hty));
        }
        else
        {
            // Quota destra: dal punto alto destro al fondo
            double topRightY = outerRect.Top + (double)(geo.HeightMm - RightDimMm(geo.Top)) * _lastScale;
            double dimX = outerRect.Right + 20;
            ctx.DrawLine(pen, new Point(dimX, topRightY), new Point(dimX, outerRect.Bottom));
            ctx.DrawLine(pen, new Point(dimX - 4, topRightY), new Point(dimX + 4, topRightY));
            ctx.DrawLine(pen, new Point(dimX - 4, outerRect.Bottom), new Point(dimX + 4, outerRect.Bottom));

            var heightRightText = MakeText(((int)RightDimMm(geo.Top)).ToString("0", CultureInfo.CurrentCulture), 13, textColor);
            double htyR = topRightY + (outerRect.Bottom - topRightY - heightRightText.Height) / 2.0;
            ctx.DrawText(heightRightText, new Point(dimX + 6, htyR));

            // Quota sinistra: dal punto alto sinistro al fondo
            double topLeftY = outerRect.Top + (double)(geo.HeightMm - geo.Top.HeightLeftMm) * _lastScale;
            double dimXL = outerRect.Left - 20;
            ctx.DrawLine(pen, new Point(dimXL, topLeftY), new Point(dimXL, outerRect.Bottom));
            ctx.DrawLine(pen, new Point(dimXL - 4, topLeftY), new Point(dimXL + 4, topLeftY));
            ctx.DrawLine(pen, new Point(dimXL - 4, outerRect.Bottom), new Point(dimXL + 4, outerRect.Bottom));

            var heightLeftText = MakeText(((int)geo.Top.HeightLeftMm).ToString("0", CultureInfo.CurrentCulture), 13, textColor);
            double htyL = topLeftY + (outerRect.Bottom - topLeftY - heightLeftText.Height) / 2.0;
            ctx.DrawText(heightLeftText, new Point(dimXL - 6 - heightLeftText.Width, htyL));
        }
    }

    private static void DrawCenteredText(DrawingContext ctx, string text, Rect rect, double size, Color color)
    {
        var ft = MakeText(text, size, color);
        double x = rect.X + (rect.Width - ft.Width) / 2.0;
        double y = rect.Y + (rect.Height - ft.Height) / 2.0;
        ctx.DrawText(ft, new Point(x, y));
    }

    private static FormattedText MakeText(string text, double size, Color color)
    {
        return new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            size,
            new SolidColorBrush(color));
    }


    private Point[] ToPxPoints(GeoRect r)
    {
        return
        [
            new Point(_lastOriginX + (double)r.X * _lastScale, _lastOriginY + (double)r.Bottom * _lastScale),
            new Point(_lastOriginX + (double)(r.X + r.Width) * _lastScale, _lastOriginY + (double)r.Bottom * _lastScale),
            new Point(_lastOriginX + (double)(r.X + r.Width) * _lastScale, _lastOriginY + (double)(r.TopRightY ?? r.Y) * _lastScale),
            new Point(_lastOriginX + (double)r.X * _lastScale, _lastOriginY + (double)(r.TopLeftY ?? r.Y) * _lastScale),
        ];
    }

    /// <summary>
    /// Converte coordinate in millimetri in pixel usando l'origine e la scala correnti.
    /// </summary>
    private Point ToPx(decimal x, decimal y) =>
        new(_lastOriginX + (double)x * _lastScale,
            _lastOriginY + (double)y * _lastScale);

    /// <summary>
    /// Costruisce la geometria Avalonia per un GeoRect.
    /// Se non inclinato restituisce un rettangolo; altrimenti traccia il contorno
    /// con il lato alto rettilineo o curvo (arco).
    /// </summary>
    private Geometry ToShape(GeoRect r)
    {
        if (!r.IsSlanted)
            return new RectangleGeometry(ToPx(r));

        var pts = ToPxPoints(r);
        var sg  = new StreamGeometry();
        using (var c = sg.Open())
        {
            c.BeginFigure(pts[0], true);
            c.LineTo(pts[1]);
            foreach (var (x, y) in r.TopEdgePoints())
                c.LineTo(ToPx(x, y));
            c.EndFigure(true);
        }
        return sg;
    }

    // Quota a destra: per l'arco l'altezza in chiave, per l'inclinata l'altezza destra
    private static decimal RightDimMm(TopShape top) => top is ArchedTop ? top.BoxHeightMm : top.HeightRightMm;

    private static GeoRect Inner(GeoRect r, decimal face, TopShape? top)
    {
        var inner = new GeoRect(r.X + face, r.Y + face, r.Width - 2 * face, r.Height - 2 * face);
        if (top is not null && r.IsSlanted)
            return top.Slant(inner);
        return inner;
    }

    private static void DrawCornerJointsPoly(DrawingContext ctx, Pen pen, Point[] outer, Point[] inner, CornerJoint joint, bool slanted)
    {
        for (int i = 0; i < 4; i++)
        {
            if (i >= 2 && slanted)
            {
                ctx.DrawLine(pen, outer[i], inner[i]);
                continue;
            }

            switch (joint)
            {
                case CornerJoint.Miter45:
                    ctx.DrawLine(pen, outer[i], inner[i]);
                    break;

                case CornerJoint.Butt90VerticalThrough:
                    if (i < 2)
                        ctx.DrawLine(pen, new Point(inner[i].X, outer[i].Y), inner[i]);
                    else
                        ctx.DrawLine(pen, new Point(inner[i].X, outer[i].Y), inner[i]);
                    break;

                case CornerJoint.Butt90HorizontalThrough:
                    if (i < 2)
                        ctx.DrawLine(pen, new Point(outer[i].X, inner[i].Y), inner[i]);
                    else
                        ctx.DrawLine(pen, new Point(outer[i].X, inner[i].Y), inner[i]);
                    break;
            }
        }
    }
}
