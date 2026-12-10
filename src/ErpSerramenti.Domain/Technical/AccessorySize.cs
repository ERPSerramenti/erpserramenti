namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Misure dell'accessorio calcolate dalla finestra.
/// </summary>
/// <param name="WidthMm">Larghezza dell'accessorio in millimetri.</param>
/// <param name="HeightMm">Altezza dell'accessorio in millimetri.</param>
/// <param name="DepthMm">Profondità dell'accessorio in millimetri (opzionale).</param>
public sealed record AccessorySize(decimal WidthMm, decimal HeightMm, decimal? DepthMm);
