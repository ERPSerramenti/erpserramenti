using DomainException = ErpSerramenti.Domain.Common.DomainException;
using System.Globalization;
using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using CSMath;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Domain;

namespace ErpSerramenti.Infrastructure.Profiles;

/// <summary>
/// Importatore di sezioni di profilo basato su ACadSharp.
/// </summary>
public sealed class AcadSectionImporter : ISectionImporter
{
    private const string NumberFormat = "0.###";

    /// <inheritdoc />
    public SectionImportResult Import(string fileName, byte[] content)
    {
        string extension = Path.GetExtension(fileName).ToLowerInvariant();
        CadDocument doc = extension switch
        {
            ".dxf" => ReadDocument(content, DxfReader.Read),
            ".dwg" => ReadDocument(content, DwgReader.Read),
            _ => throw new DomainException("Formato non supportato: usare file DXF o DWG.")
        };

        List<Line> lines = [];
        List<LwPolyline> polylines = [];
        List<Arc> arcs = [];
        List<Circle> circles = [];
        Dictionary<string, int> ignoredCounts = [];
        int entityCount = 0;

        foreach (Entity entity in doc.Entities)
        {
            switch (entity)
            {
                case Line line:
                    lines.Add(line);
                    entityCount++;
                    break;
                case LwPolyline polyline:
                    polylines.Add(polyline);
                    entityCount++;
                    break;
                case Arc arc:
                    arcs.Add(arc);
                    entityCount++;
                    break;
                case Circle circle:
                    circles.Add(circle);
                    entityCount++;
                    break;
                default:
                    string typeName = entity.GetType().Name;
                    ignoredCounts.TryGetValue(typeName, out int count);
                    ignoredCounts[typeName] = count + 1;
                    break;
            }
        }

        if (entityCount == 0)
        {
            throw new DomainException(
                "Il disegno non contiene linee, polilinee, archi o cerchi.");
        }

        double minX = double.MaxValue, minY = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue;

        foreach (Entity entity in doc.Entities)
        {
            if (entity is Line or LwPolyline or Arc or Circle)
            {
                BoundingBox bb = entity.GetBoundingBox();
                if (bb.Min.X < minX) minX = bb.Min.X;
                if (bb.Min.Y < minY) minY = bb.Min.Y;
                if (bb.Max.X > maxX) maxX = bb.Max.X;
                if (bb.Max.Y > maxY) maxY = bb.Max.Y;
            }
        }

        List<string> warnings = [];

        foreach (KeyValuePair<string, int> kvp in ignoredCounts)
        {
            warnings.Add($"Ignorate {kvp.Value} entità di tipo {kvp.Key}");
        }

        bool bulgeWarningAdded = false;
        List<string> pathParts = [];

        foreach (Line line in lines)
        {
            double x1 = line.StartPoint.X - minX;
            double y1 = maxY - line.StartPoint.Y;
            double x2 = line.EndPoint.X - minX;
            double y2 = maxY - line.EndPoint.Y;
            pathParts.Add($"M {Fmt(x1)} {Fmt(y1)} L {Fmt(x2)} {Fmt(y2)}");
        }

        foreach (LwPolyline polyline in polylines)
        {
            IReadOnlyList<LwPolyline.Vertex> vertices = polyline.Vertices;
            if (vertices.Count == 0) continue;

            LwPolyline.Vertex first = vertices[0];
            pathParts.Add($"M {Fmt(first.Location.X - minX)} {Fmt(maxY - first.Location.Y)}");

            for (int i = 1; i < vertices.Count; i++)
            {
                LwPolyline.Vertex v = vertices[i];
                pathParts.Add($"L {Fmt(v.Location.X - minX)} {Fmt(maxY - v.Location.Y)}");
            }

            if (!bulgeWarningAdded)
            {
                foreach (LwPolyline.Vertex v in vertices)
                {
                    if (v.Bulge != 0.0)
                    {
                        warnings.Add("Le curve delle polilinee sono approssimate con segmenti.");
                        bulgeWarningAdded = true;
                        break;
                    }
                }
            }

            if (polyline.IsClosed)
            {
                pathParts.Add("Z");
            }
        }

        foreach (Arc arc in arcs)
        {
            double cx = arc.Center.X;
            double cy = arc.Center.Y;
            double r = arc.Radius;
            double startAngle = arc.StartAngle;
            double endAngle = arc.EndAngle;

            double sweepAngle = endAngle - startAngle;
            if (sweepAngle < 0) sweepAngle += 2 * Math.PI;

            double startX = cx + r * Math.Cos(startAngle);
            double startY = cy + r * Math.Sin(startAngle);
            double endX = cx + r * Math.Cos(endAngle);
            double endY = cy + r * Math.Sin(endAngle);

            int largeArc = sweepAngle > Math.PI ? 1 : 0;

            pathParts.Add(
                $"M {Fmt(startX - minX)} {Fmt(maxY - startY)} " +
                $"A {Fmt(r)} {Fmt(r)} 0 {largeArc} 0 {Fmt(endX - minX)} {Fmt(maxY - endY)}");
        }

        foreach (Circle circle in circles)
        {
            double cx = circle.Center.X;
            double cy = circle.Center.Y;
            double r = circle.Radius;

            double startX = cx + r;
            double startY = cy;
            double midX = cx - r;
            double midY = cy;

            pathParts.Add(
                $"M {Fmt(startX - minX)} {Fmt(maxY - startY)} " +
                $"A {Fmt(r)} {Fmt(r)} 0 0 0 {Fmt(midX - minX)} {Fmt(maxY - midY)}");
            pathParts.Add(
                $"A {Fmt(r)} {Fmt(r)} 0 0 0 {Fmt(startX - minX)} {Fmt(maxY - startY)}");
        }

        string svgPath = string.Join(" ", pathParts);
        decimal width = (decimal)Math.Round(maxX - minX, 2, MidpointRounding.AwayFromZero);
        decimal height = (decimal)Math.Round(maxY - minY, 2, MidpointRounding.AwayFromZero);

        return new SectionImportResult(width, height, svgPath, entityCount, warnings);
    }

    private static CadDocument ReadDocument(
        byte[] content,
        Func<Stream, NotificationEventHandler?, CadDocument> reader)
    {
        try
        {
            using MemoryStream stream = new(content);
            return reader(stream, null);
        }
        catch (Exception ex)
        {
            throw new DomainException("Impossibile leggere il disegno: " + ex.Message);
        }
    }

    private static string Fmt(double value) =>
        value.ToString(NumberFormat, CultureInfo.InvariantCulture);
}
