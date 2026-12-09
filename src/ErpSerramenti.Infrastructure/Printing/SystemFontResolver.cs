using PdfSharp.Fonts;

namespace ErpSerramenti.Infrastructure.Printing;

/// <summary>
/// Risolvente di font di sistema per PDFsharp/MigraDoc.
/// Usa una famiglia unica "ErpSans" con regular e bold, cercando file TTF nei percorsi di sistema.
/// </summary>
public sealed class SystemFontResolver : IFontResolver
{
    private static readonly object _lock = new();
    private static readonly Dictionary<string, byte[]> _cache = new();
    private static bool _registered;

    private static readonly string[] RegularPaths =
    [
        @"C:\Windows\Fonts\arial.ttf",
        "/System/Library/Fonts/Supplemental/Arial.ttf",
        "/Library/Fonts/Arial.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
        "/usr/share/fonts/TTF/DejaVuSans.ttf",
    ];

    private static readonly string[] BoldPaths =
    [
        @"C:\Windows\Fonts\arialbd.ttf",
        "/System/Library/Fonts/Supplemental/Arial Bold.ttf",
        "/Library/Fonts/Arial Bold.ttf",
        "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
        "/usr/share/fonts/TTF/DejaVuSans-Bold.ttf",
    ];

    /// <summary>
    /// Registra il risolvente di font una sola volta a livello globale.
    /// </summary>
    public static void EnsureRegistered()
    {
        lock (_lock)
        {
            if (!_registered)
            {
                GlobalFontSettings.FontResolver ??= new SystemFontResolver();
                _registered = true;
            }
        }
    }

    /// <inheritdoc/>
    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic)
        => new(bold ? "ErpSans#b" : "ErpSans#r");

    /// <inheritdoc/>
    public byte[] GetFont(string faceName)
    {
        if (_cache.TryGetValue(faceName, out var cached))
            return cached;

        var paths = faceName.EndsWith("#b", StringComparison.Ordinal) ? BoldPaths : RegularPaths;
        foreach (var path in paths)
        {
            if (File.Exists(path))
            {
                var bytes = File.ReadAllBytes(path);
                _cache[faceName] = bytes;
                return bytes;
            }
        }

        throw new InvalidOperationException("Nessun font di sistema trovato per la stampa.");
    }
}
