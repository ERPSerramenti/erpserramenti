using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using SkiaSharp;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Implementazione di <see cref="IImageResizer"/> basata su SkiaSharp.
/// </summary>
public sealed class SkiaImageResizer : IImageResizer
{
    /// <inheritdoc />
    public byte[] ResizeToJpeg(byte[] source, int maxSide, int quality)
    {
        if (source is null || source.Length == 0)
            throw new DomainException("Il file non è un'immagine che il programma sa leggere (usa JPG, PNG o WebP).");

        using var stream = new SKMemoryStream(source);
        using var codec = SKCodec.Create(stream);
        if (codec is null)
            throw new DomainException("Il file non è un'immagine che il programma sa leggere (usa JPG, PNG o WebP).");

        using var bitmap = SKBitmap.Decode(codec);
        if (bitmap is null)
            throw new DomainException("Il file non è un'immagine che il programma sa leggere (usa JPG, PNG o WebP).");

        var width = bitmap.Width;
        var height = bitmap.Height;
        var scale = Math.Min(1.0, (double)maxSide / Math.Max(width, height));
        var newW = Math.Max(1, (int)Math.Round(width * scale));
        var newH = Math.Max(1, (int)Math.Round(height * scale));

        var origin = codec.EncodedOrigin;
        var swapDimensions = origin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom;
        // Misure finali dopo la rotazione: per 90° e 270° larghezza e altezza si scambiano.
        var outW = swapDimensions ? newH : newW;
        var outH = swapDimensions ? newW : newH;

        using var surface = SKSurface.Create(new SKImageInfo(outW, outH, SKColorType.Rgba8888, SKAlphaType.Premul));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using var image = SKImage.FromBitmap(bitmap);

        canvas.Save();
        switch (origin)
        {
            case SKEncodedOrigin.RightTop:
                canvas.Translate(outW, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.Translate(outW, outH);
                canvas.RotateDegrees(180);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, outH);
                canvas.RotateDegrees(270);
                break;
        }

        canvas.DrawImage(image, new SKRect(0, 0, newW, newH), new SKSamplingOptions(SKCubicResampler.Mitchell));
        canvas.Restore();

        using var snapshot = surface.Snapshot();
        using var data = snapshot.Encode(SKEncodedImageFormat.Jpeg, quality);
        return data.ToArray();
    }
}
