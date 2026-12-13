using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Impostazioni dei costi di manodopera, spese generali e ricarico per un'azienda.
/// Una sola riga per azienda.
/// </summary>
public class CostSettings : Entity
{
    /// <summary>Costo orario della manodopera in €/h (0..1000).</summary>
    public decimal LaborHourlyRate { get; private set; }

    /// <summary>Minuti di lavorazione base per ogni serramento (0..10000).</summary>
    public decimal LaborMinutesPerPiece { get; private set; }

    /// <summary>Minuti aggiuntivi per ogni anta (0..10000).</summary>
    public decimal LaborMinutesPerSash { get; private set; }

    /// <summary>Minuti aggiuntivi per m² di serramento (0..10000).</summary>
    public decimal LaborMinutesPerSquareMeter { get; private set; }

    /// <summary>Spese generali in % su materiali + manodopera (0..300).</summary>
    public decimal OverheadPercent { get; private set; }

    /// <summary>Ricarico % sul costo per il prezzo quando la misura non è nel listino (0 = non usare, 0..1000).</summary>
    public decimal MarkupPercent { get; private set; }

    /// <summary>
    /// Crea un'istanza di <see cref="CostSettings"/> con tutti i valori a zero.
    /// </summary>
    public CostSettings()
    {
        Update(0m, 0m, 0m, 0m, 0m, 0m);
    }

    /// <summary>
    /// Aggiorna le impostazioni dei costi validando ogni valore.
    /// </summary>
    /// <param name="laborHourlyRate">Costo orario manodopera €/h (0..1000).</param>
    /// <param name="laborMinutesPerPiece">Minuti di lavorazione per pezzo (0..10000).</param>
    /// <param name="laborMinutesPerSash">Minuti extra per anta (0..10000).</param>
    /// <param name="laborMinutesPerSquareMeter">Minuti extra per m² (0..10000).</param>
    /// <param name="overheadPercent">Spese generali % (0..300).</param>
    /// <param name="markupPercent">Ricarico % (0..1000).</param>
    /// <exception cref="DomainException">Se un valore è fuori intervallo.</exception>
    public void Update(
        decimal laborHourlyRate,
        decimal laborMinutesPerPiece,
        decimal laborMinutesPerSash,
        decimal laborMinutesPerSquareMeter,
        decimal overheadPercent,
        decimal markupPercent)
    {
        if (laborHourlyRate < 0m || laborHourlyRate > 1000m)
            throw new DomainException("Il costo orario deve essere tra 0 e 1000.");

        if (laborMinutesPerPiece < 0m || laborMinutesPerPiece > 10000m)
            throw new DomainException("I minuti per pezzo devono essere tra 0 e 10000.");

        if (laborMinutesPerSash < 0m || laborMinutesPerSash > 10000m)
            throw new DomainException("I minuti per anta devono essere tra 0 e 10000.");

        if (laborMinutesPerSquareMeter < 0m || laborMinutesPerSquareMeter > 10000m)
            throw new DomainException("I minuti per m² devono essere tra 0 e 10000.");

        if (overheadPercent < 0m || overheadPercent > 300m)
            throw new DomainException("Le spese generali devono essere tra 0 e 300.");

        if (markupPercent < 0m || markupPercent > 1000m)
            throw new DomainException("Il ricarico deve essere tra 0 e 1000.");

        LaborHourlyRate = laborHourlyRate;
        LaborMinutesPerPiece = laborMinutesPerPiece;
        LaborMinutesPerSash = laborMinutesPerSash;
        LaborMinutesPerSquareMeter = laborMinutesPerSquareMeter;
        OverheadPercent = overheadPercent;
        MarkupPercent = markupPercent;
    }

    /// <summary>
    /// Calcola i minuti totali di manodopera per un serramento date le dimensioni e il numero di ante.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <param name="sashCount">Numero di ante.</param>
    /// <returns>Minuti totali arrotondati a 2 decimali.</returns>
    public decimal LaborMinutesFor(int widthMm, int heightMm, int sashCount)
    {
        var areaSquareMeters = widthMm * heightMm / 1_000_000m;
        var total = LaborMinutesPerPiece
                    + LaborMinutesPerSash * sashCount
                    + LaborMinutesPerSquareMeter * areaSquareMeters;

        return Math.Round(total, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Calcola il prezzo a partire dal costo applicando il ricarico.
    /// </summary>
    /// <param name="cost">Costo del prodotto.</param>
    /// <returns>Prezzo con ricarico, oppure <c>null</c> se il ricarico è 0 o il costo è non positivo.</returns>
    public decimal? MarkupPriceFor(decimal cost)
    {
        if (MarkupPercent == 0m || cost <= 0m)
            return null;

        return Math.Round(cost * (1m + MarkupPercent / 100m), 2, MidpointRounding.AwayFromZero);
    }
}
