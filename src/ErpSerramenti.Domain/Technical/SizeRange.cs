namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Intervallo di dimensioni (larghezza e altezza in millimetri) per il filtro delle regole.
/// I valori null indicano nessun limite.
/// </summary>
public sealed record SizeRange(int? MinWidthMm, int? MaxWidthMm, int? MinHeightMm, int? MaxHeightMm)
{
    /// <summary>
    /// Intervallo senza restrizioni (tutti i valori null).
    /// </summary>
    public static SizeRange Any => new(null, null, null, null);

    /// <summary>
    /// Verifica se le dimensioni specificate rientrano nell'intervallo.
    /// I limiti null sono considerati come nessun limite.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>true se le dimensioni sono comprese nell'intervallo.</returns>
    public bool Contains(int widthMm, int heightMm)
    {
        if (MinWidthMm.HasValue && widthMm < MinWidthMm.Value) return false;
        if (MaxWidthMm.HasValue && widthMm > MaxWidthMm.Value) return false;
        if (MinHeightMm.HasValue && heightMm < MinHeightMm.Value) return false;
        if (MaxHeightMm.HasValue && heightMm > MaxHeightMm.Value) return false;
        return true;
    }

    /// <summary>
    /// Valida l'intervallo: i valori presenti devono essere positivi e il massimo non deve essere inferiore al minimo.
    /// </summary>
    /// <exception cref="Domain.Common.DomainException">Se i valori non sono validi.</exception>
    public void Validate()
    {
        if (MinWidthMm.HasValue && MinWidthMm.Value <= 0)
            throw new Domain.Common.DomainException("La larghezza minima deve essere un valore positivo.");
        if (MaxWidthMm.HasValue && MaxWidthMm.Value <= 0)
            throw new Domain.Common.DomainException("La larghezza massima deve essere un valore positivo.");
        if (MinHeightMm.HasValue && MinHeightMm.Value <= 0)
            throw new Domain.Common.DomainException("L'altezza minima deve essere un valore positivo.");
        if (MaxHeightMm.HasValue && MaxHeightMm.Value <= 0)
            throw new Domain.Common.DomainException("L'altezza massima deve essere un valore positivo.");
        if (MinWidthMm.HasValue && MaxWidthMm.HasValue && MaxWidthMm.Value < MinWidthMm.Value)
            throw new Domain.Common.DomainException("La larghezza massima non può essere inferiore alla larghezza minima.");
        if (MinHeightMm.HasValue && MaxHeightMm.HasValue && MaxHeightMm.Value < MinHeightMm.Value)
            throw new Domain.Common.DomainException("L'altezza massima non può essere inferiore all'altezza minima.");
    }
}
