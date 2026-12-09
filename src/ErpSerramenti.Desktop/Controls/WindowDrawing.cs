using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.Controls;

/// <summary>
/// Controllo che disegna il prospetto di una finestra vista dall'interno,
/// con telaio, ante, vetri, simboli di apertura, maniglie e quote.
/// </summary>
public sealed class WindowDrawing : Control
{
    /// <summary>Larghezza della finestra in millimetri.</summary>
    public static readonly StyledProperty<int> WidthMmProperty =
        AvaloniaProperty.Register<WindowDrawing, int>(nameof(WidthMm));

    /// <summary>Altezza della finestra in millimetri.</summary>
    public static readonly StyledProperty<int> HeightMmProperty =
        AvaloniaProperty.Register<WindowDrawing, int>(nameof(HeightMm));

    /// <summary>Numero di ante della finestra.</summary>
    public static readonly StyledProperty<int> SashCountProperty =
        AvaloniaProperty.Register<WindowDrawing, int>(nameof(SashCount), 1);

    /// <summary>Tipo di apertura della finestra.</summary>
    public static readonly StyledProperty<OpeningKind> KindProperty =
        AvaloniaProperty.Register<WindowDrawing, OpeningKind>(nameof(Kind));

    /// <summary>Lato delle cerniere dell'anta principale.</summary>
    public static readonly StyledProperty<HandSide> HingeSideProperty =
        AvaloniaProperty.Register<WindowDrawing, HandSide>(nameof(HingeSide));

    /// <summary>Spessore della faccia del telaio in millimetri.</summary>
    public static readonly StyledProperty<double> FrameFaceMmProperty =
        AvaloniaProperty.Register<WindowDrawing, double>(nameof(FrameFaceMm), 70.0);

    /// <summary>Spessore della faccia dell'anta in millimetri.</summary>
    public static readonly StyledProperty<double> SashFaceMmProperty =
        AvaloniaProperty.Register<WindowDrawing, double>(nameof(SashFaceMm), 80.0);

    /// <summary>Larghezza della finestra in millimetri.</summary>
    public int WidthMm { get => GetValue(WidthMmProperty); set => SetValue(WidthMmProperty, value); }

    /// <summary>Altezza della finestra in millimetri.</summary>
    public int HeightMm { get => GetValue(HeightMmProperty); set => SetValue(HeightMmProperty, value); }

    /// <summary>Numero di ante della finestra.</summary>
    public int SashCount { get => GetValue(SashCountProperty); set => SetValue(SashCountProperty, value); }

    /// <summary>Tipo di apertura della finestra.</summary>
    public OpeningKind Kind { get => GetValue(KindProperty); set => SetValue(KindProperty, value); }

    /// <summary>Lato delle cerniere dell'anta principale.</summary>
    public HandSide HingeSide { get => GetValue(HingeSideProperty); set => SetValue(HingeSideProperty, value); }

    /// <summary>Spessore della faccia del telaio in millimetri.</summary>
    public double FrameFaceMm { get => GetValue(FrameFaceMmProperty); set => SetValue(FrameFaceMmProperty, value); }

    /// <summary>Spessore della faccia dell'anta in millimetri.</summary>
    public double SashFaceMm { get => GetValue(SashFaceMmProperty); set => SetValue(SashFaceMmProperty, value); }

    static WindowDrawing()
    {
        AffectsRender<WindowDrawing>(
            WidthMmProperty, HeightMmProperty, SashCountProperty,
            KindProperty, HingeSideProperty, FrameFaceMmProperty, SashFaceMmProperty);
    }

    /// <summary>
    /// Disegna il prospetto della finestra nel contesto grafico fornito.
    /// </summary>
    /// <param name="context">Contesto di disegno Avalonia.</param>
    public override void Render(DrawingContext context)
    {
        var bounds = Bounds;

        if (WidthMm <= 0 || HeightMm <= 0)
        {
            DrawPlaceholder(context, bounds);
            return;
        }

        const double margin = 50.0;
        const double topMargin = 10.0;
        const double leftMargin = 10.0;

        double areaW = bounds.Width - margin - leftMargin;
        double areaH = bounds.Height - margin - topMargin;

        if (areaW <= 0 || areaH <= 0)
        {
            DrawPlaceholder(context, bounds);
            return;
        }

        double scale = Math.Min(areaW / WidthMm, areaH / HeightMm);
        double frameW = WidthMm * scale;
        double frameH = HeightMm * scale;
        double originX = leftMargin;
        double originY = topMargin;

        var frameRect = new Rect(originX, originY, frameW, frameH);

        var frameFill = new SolidColorBrush(Color.Parse("#D9D9D9"));
        var framePen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 1.2);
        var glassFill = new SolidColorBrush(Color.Parse("#BFE0F5"));
        var glassPen = new Pen(new SolidColorBrush(Color.Parse("#3A3A3A")), 0.8);
        var symbolPen = new Pen(new SolidColorBrush(Color.Parse("#2B2B2B")), 1.0, DashStyle.Dash);
        var handleBrush = new SolidColorBrush(Color.Parse("#3A3A3A"));
        var dimLinePen = new Pen(new SolidColorBrush(Color.Parse("#8A8A8A")), 1.0);
        var dimTextBrush = new SolidColorBrush(Color.Parse("#9A9A9A"));

        context.DrawRectangle(frameFill, framePen, frameRect);

        double frameFacePx = FrameFaceMm * scale;
        var lightRect = frameRect.Deflate(frameFacePx);

        if (Kind == OpeningKind.Fixed || SashCount <= 0)
        {
            context.DrawRectangle(glassFill, glassPen, lightRect);
            DrawDimensions(context, frameRect, dimLinePen, dimTextBrush);
            return;
        }

        double sashWidth = lightRect.Width / SashCount;

        for (int i = 0; i < SashCount; i++)
        {
            double sashX = lightRect.X + i * sashWidth;
            var sashRect = new Rect(sashX, lightRect.Y, sashWidth, lightRect.Height);
            context.DrawRectangle(frameFill, framePen, sashRect);

            double sashFacePx = SashFaceMm * scale;
            var glassRect = sashRect.Deflate(sashFacePx);
            context.DrawRectangle(glassFill, glassPen, glassRect);

            HandSide hinge = GetHingeSide(i);
            DrawOpeningSymbols(context, glassRect, hinge, symbolPen);
            DrawHandle(context, sashRect, glassRect, hinge, handleBrush);
        }

        DrawDimensions(context, frameRect, dimLinePen, dimTextBrush);
    }

    /// <summary>Determina il lato delle cerniere per l'anta i-esima.</summary>
    private HandSide GetHingeSide(int index)
    {
        if (SashCount == 1)
            return HingeSide == HandSide.None ? HandSide.Left : HingeSide;
        if (SashCount == 2)
            return index == 0 ? HandSide.Left : HandSide.Right;
        return index % 2 == 0 ? HandSide.Left : HandSide.Right;
    }

    /// <summary>Disegna i simboli di apertura sul vetro dell'anta.</summary>
    private void DrawOpeningSymbols(DrawingContext ctx, Rect glass, HandSide hinge, Pen pen)
    {
        bool hingeLeft = hinge == HandSide.Left;
        double l = glass.X, r = glass.X + glass.Width;
        double t = glass.Y, b = glass.Y + glass.Height;
        double midX = glass.X + glass.Width / 2.0;
        double midY = glass.Y + glass.Height / 2.0;

        switch (Kind)
        {
            case OpeningKind.Casement:
            case OpeningKind.Door:
                DrawCasementSymbol(ctx, glass, hingeLeft, pen);
                break;

            case OpeningKind.TiltTurn:
                DrawCasementSymbol(ctx, glass, hingeLeft, pen);
                DrawTiltSymbol(ctx, glass, pen);
                break;

            case OpeningKind.Tilt:
                DrawTiltSymbol(ctx, glass, pen);
                break;

            case OpeningKind.Sliding:
            case OpeningKind.LiftSliding:
                DrawSlidingSymbol(ctx, glass, hingeLeft, pen);
                break;
        }
    }

    /// <summary>Disegna il simbolo a triangolo per apertura a battente.</summary>
    private static void DrawCasementSymbol(DrawingContext ctx, Rect glass, bool hingeLeft, Pen pen)
    {
        double l = glass.X, r = glass.X + glass.Width;
        double t = glass.Y, b = glass.Y + glass.Height;
        double midY = glass.Y + glass.Height / 2.0;

        if (hingeLeft)
        {
            ctx.DrawLine(pen, new Point(l, t), new Point(r, midY));
            ctx.DrawLine(pen, new Point(l, b), new Point(r, midY));
        }
        else
        {
            ctx.DrawLine(pen, new Point(r, t), new Point(l, midY));
            ctx.DrawLine(pen, new Point(r, b), new Point(l, midY));
        }
    }

    /// <summary>Disegna il simbolo a V rovesciata per apertura a bilico.</summary>
    private static void DrawTiltSymbol(DrawingContext ctx, Rect glass, Pen pen)
    {
        double l = glass.X, r = glass.X + glass.Width;
        double b = glass.Y + glass.Height;
        double midX = glass.X + glass.Width / 2.0;
        double t = glass.Y;

        ctx.DrawLine(pen, new Point(l, b), new Point(midX, t));
        ctx.DrawLine(pen, new Point(r, b), new Point(midX, t));
    }

    /// <summary>Disegna la freccia orizzontale per finestre scorrevoli.</summary>
    private static void DrawSlidingSymbol(DrawingContext ctx, Rect glass, bool hingeLeft, Pen pen)
    {
        double midY = glass.Y + glass.Height / 2.0;
        double arrowLen = glass.Width / 2.0;
        double startX, endX;

        if (hingeLeft)
        {
            startX = glass.X + glass.Width;
            endX = startX - arrowLen;
        }
        else
        {
            startX = glass.X;
            endX = startX + arrowLen;
        }

        ctx.DrawLine(pen, new Point(startX, midY), new Point(endX, midY));

        double headLen = arrowLen * 0.25;
        double headAngle = Math.PI / 6.0;
        double dir = hingeLeft ? -1.0 : 1.0;

        ctx.DrawLine(pen, new Point(endX, midY),
            new Point(endX + dir * headLen * Math.Cos(headAngle), midY - headLen * Math.Sin(headAngle)));
        ctx.DrawLine(pen, new Point(endX, midY),
            new Point(endX + dir * headLen * Math.Cos(headAngle), midY + headLen * Math.Sin(headAngle)));
    }

    /// <summary>Disegna la maniglia sull'anta.</summary>
    private void DrawHandle(DrawingContext ctx, Rect sash, Rect glass, HandSide hinge, IBrush brush)
    {
        if (Kind == OpeningKind.Tilt)
        {
            double hx = sash.X + sash.Width / 2.0 - 9.0;
            double hy = sash.Y + (glass.Y - sash.Y) / 2.0 - 2.0;
            ctx.DrawRectangle(brush, null, new Rect(hx, hy, 18, 4));
            return;
        }

        bool hingeLeft = hinge == HandSide.Left;
        double frameBand = (sash.Width - glass.Width) / 2.0;
        double handleX = hingeLeft
            ? sash.X + sash.Width - frameBand / 2.0 - 2.0
            : sash.X + frameBand / 2.0 - 2.0;
        double handleY = sash.Y + sash.Height / 2.0 - 9.0;

        ctx.DrawRectangle(brush, null, new Rect(handleX, handleY, 4, 18));
    }

    /// <summary>Disegna le quote di larghezza e altezza sotto e a destra del telaio.</summary>
    private void DrawDimensions(DrawingContext ctx, Rect frame, Pen linePen, IBrush textBrush)
    {
        double gap = 18.0;
        double tick = 8.0;

        // Quote orizzontali (larghezza) sotto il telaio
        double dimY = frame.Y + frame.Height + gap;
        ctx.DrawLine(linePen, new Point(frame.X, dimY), new Point(frame.X + frame.Width, dimY));
        ctx.DrawLine(linePen, new Point(frame.X, dimY - tick / 2.0), new Point(frame.X, dimY + tick / 2.0));
        ctx.DrawLine(linePen, new Point(frame.X + frame.Width, dimY - tick / 2.0),
            new Point(frame.X + frame.Width, dimY + tick / 2.0));

        var widthText = new FormattedText(
            $"{WidthMm}",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            13,
            textBrush);

        double wtx = frame.X + (frame.Width - widthText.Width) / 2.0;
        double wty = dimY + 4.0;
        ctx.DrawText(widthText, new Point(wtx, wty));

        // Quote verticali (altezza) a destra del telaio
        double dimX = frame.X + frame.Width + gap;
        ctx.DrawLine(linePen, new Point(dimX, frame.Y), new Point(dimX, frame.Y + frame.Height));
        ctx.DrawLine(linePen, new Point(dimX - tick / 2.0, frame.Y),
            new Point(dimX + tick / 2.0, frame.Y));
        ctx.DrawLine(linePen, new Point(dimX - tick / 2.0, frame.Y + frame.Height),
            new Point(dimX + tick / 2.0, frame.Y + frame.Height));

        var heightText = new FormattedText(
            $"{HeightMm}",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            13,
            textBrush);

        double htx = dimX + 6.0;
        double hty = frame.Y + (frame.Height - heightText.Height) / 2.0;
        ctx.DrawText(heightText, new Point(htx, hty));
    }

    /// <summary>Disegna il messaggio di configurazione mancante al centro del controllo.</summary>
    private static void DrawPlaceholder(DrawingContext ctx, Rect bounds)
    {
        var text = new FormattedText(
            "Imposta larghezza e altezza",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            13,
            Brushes.Black);

        double x = bounds.X + (bounds.Width - text.Width) / 2.0;
        double y = bounds.Y + (bounds.Height - text.Height) / 2.0;
        ctx.DrawText(text, new Point(x, y));
    }
}
