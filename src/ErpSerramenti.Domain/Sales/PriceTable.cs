using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Sales;

/// <summary>
/// Tabella di prezzi all'interno di un listino di vendita.
/// </summary>
public class PriceTable : Entity
{
    private readonly List<PriceCell> _cells = [];

    /// <summary>Identificatore del listino di appartenenza.</summary>
    public int PriceListId { get; private set; }

    /// <summary>Identificatore della tipologia di apertura.</summary>
    public int OpeningTypeId { get; private set; }

    /// <summary>Identificatore del sistema (opzionale).</summary>
    public int? SystemId { get; private set; }

    /// <summary>Modalità di calcolo del listino.</summary>
    public PriceTableMode Mode { get; private set; }

    /// <summary>Prezzo al metro quadro (usato in modalità PerSquareMeter).</summary>
    public decimal PricePerSquareMeter { get; private set; }

    /// <summary>Metri quadri minimi fatturabili.</summary>
    public decimal MinimumSquareMeters { get; private set; }

    /// <summary>Collezione delle celle di prezzo (modalità Grid).</summary>
    public IReadOnlyList<PriceCell> Cells => _cells.AsReadOnly();

    /// <summary>Costruttore privato per EF Core.</summary>
    private PriceTable() { }

    /// <summary>
    /// Crea una nuova tabella di prezzi.
    /// </summary>
    /// <param name="priceListId">Identificatore del listino.</param>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <param name="systemId">Identificatore del sistema (opzionale).</param>
    /// <param name="mode">Modalità di calcolo.</param>
    internal PriceTable(int priceListId, int openingTypeId, int? systemId, PriceTableMode mode)
    {
        PriceListId = priceListId;
        OpeningTypeId = openingTypeId;
        SystemId = systemId;
        Mode = mode;
    }

    /// <summary>
    /// Sposta la tabella su un'altra tipologia o sistema, tenendo i prezzi.
    /// </summary>
    internal void Reassign(int openingTypeId, int? systemId)
    {
        if (openingTypeId <= 0)
            throw new DomainException("Scegli la tipologia della tabella.");
        OpeningTypeId = openingTypeId;
        SystemId = systemId;
    }

    /// <summary>
    /// Imposta il prezzo al metro quadro e i metri quadri minimi.
    /// </summary>
    /// <param name="pricePerSquareMeter">Prezzo al metro quadro (>= 0).</param>
    /// <param name="minimumSquareMeters">Metri quadri minimi (>= 0).</param>
    /// <exception cref="DomainException">Se uno dei valori è negativo.</exception>
    public void SetSquareMeterPrice(decimal pricePerSquareMeter, decimal minimumSquareMeters)
    {
        if (pricePerSquareMeter < 0)
            throw new DomainException("Il prezzo al metro quadro non può essere negativo.");
        if (minimumSquareMeters < 0)
            throw new DomainException("I metri quadri minimi non possono essere negativi.");
        PricePerSquareMeter = pricePerSquareMeter;
        MinimumSquareMeters = minimumSquareMeters;
    }

    /// <summary>
    /// Imposta o aggiorna una cella di prezzo nella griglia.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri (deve essere positiva).</param>
    /// <param name="heightMm">Altezza in millimetri (deve essere positiva).</param>
    /// <param name="price">Prezzo (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se la modalità non è Grid o se i valori non sono validi.</exception>
    public void SetCell(int widthMm, int heightMm, decimal price)
    {
        if (Mode != PriceTableMode.Grid)
            throw new DomainException("Le celle di prezzo sono disponibili solo in modalità Griglia.");
        if (widthMm <= 0)
            throw new DomainException("La larghezza deve essere maggiore di zero.");
        if (heightMm <= 0)
            throw new DomainException("L'altezza deve essere maggiore di zero.");
        if (price < 0)
            throw new DomainException("Il prezzo non può essere negativo.");

        var existing = _cells.FirstOrDefault(c => c.WidthMm == widthMm && c.HeightMm == heightMm);
        if (existing is not null)
        {
            existing.SetPrice(price);
        }
        else
        {
            _cells.Add(new PriceCell(Id, widthMm, heightMm, price));
        }
    }

    /// <summary>Sostituisce tutte le celle della griglia con quelle indicate, in un colpo solo.</summary>
    public void ReplaceCells(IReadOnlyCollection<(int WidthMm, int HeightMm, decimal Price)> cells)
    {
        if (Mode != PriceTableMode.Grid)
        {
            throw new DomainException("Le celle di prezzo sono disponibili solo in modalità Griglia.");
        }

        var seen = new HashSet<(int WidthMm, int HeightMm)>();

        foreach (var (widthMm, heightMm, price) in cells)
        {
            if (widthMm <= 0)
            {
                throw new DomainException("La larghezza deve essere maggiore di zero.");
            }

            if (heightMm <= 0)
            {
                throw new DomainException("L'altezza deve essere maggiore di zero.");
            }

            if (price < 0)
            {
                throw new DomainException("Il prezzo non può essere negativo.");
            }

            if (!seen.Add((widthMm, heightMm)))
            {
                throw new DomainException($"La cella {widthMm} × {heightMm} è ripetuta.");
            }
        }

        var newKeys = new HashSet<(int WidthMm, int HeightMm)>(seen);

        _cells.RemoveAll(c => !newKeys.Contains((c.WidthMm, c.HeightMm)));

        foreach (var (widthMm, heightMm, price) in cells)
        {
            var existing = _cells.FirstOrDefault(c => c.WidthMm == widthMm && c.HeightMm == heightMm);

            if (existing is not null)
            {
                existing.SetPrice(price);
            }
            else
            {
                _cells.Add(new PriceCell(Id, widthMm, heightMm, price));
            }
        }
    }

    /// <summary>
    /// Rimuove una cella di prezzo dalla griglia.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <exception cref="DomainException">Se la cella non esiste.</exception>
    public void RemoveCell(int widthMm, int heightMm)
    {
        var cell = _cells.FirstOrDefault(c => c.WidthMm == widthMm && c.HeightMm == heightMm)
            ?? throw new DomainException("Cella di prezzo non trovata.");
        _cells.Remove(cell);
    }

    /// <summary>
    /// Restituisce i passi di larghezza distinti ordinati in modo crescente.
    /// </summary>
    /// <returns>Lista ordinata di larghezze distinte in millimetri.</returns>
    public IReadOnlyList<int> WidthSteps() =>
        _cells.Select(c => c.WidthMm).Distinct().OrderBy(w => w).ToList();

    /// <summary>
    /// Restituisce i passi di altezza distinti ordinati in modo crescente.
    /// </summary>
    /// <returns>Lista ordinata di altezze distinte in millimetri.</returns>
    public IReadOnlyList<int> HeightSteps() =>
        _cells.Select(c => c.HeightMm).Distinct().OrderBy(h => h).ToList();

    /// <summary>
    /// Calcola il prezzo base per le dimensioni specificate.
    /// </summary>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <returns>Il prezzo base, oppure null se non trovata in modalità Grid.</returns>
    public decimal? BasePriceFor(int widthMm, int heightMm)
    {
        if (Mode == PriceTableMode.PerSquareMeter)
        {
            var m2 = (decimal)widthMm * heightMm / 1_000_000m;
            if (m2 < MinimumSquareMeters)
                m2 = MinimumSquareMeters;
            return Math.Round(m2 * PricePerSquareMeter, 2, MidpointRounding.AwayFromZero);
        }

        var widthStep = WidthSteps().FirstOrDefault(w => w >= widthMm);
        var heightStep = HeightSteps().FirstOrDefault(h => h >= heightMm);

        if (widthStep == 0 && WidthSteps().Count > 0) return null;
        if (heightStep == 0 && HeightSteps().Count > 0) return null;

        var cell = _cells.FirstOrDefault(c => c.WidthMm == widthStep && c.HeightMm == heightStep);
        return cell?.Price;
    }
}
