using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Articolo di ferramenta importato da un servizio esterno, con la sua posizione sul serramento.
/// </summary>
public class HardwareSheetItem : Entity
{
    private readonly List<decimal> _lockingPinPositionsMm = [];
    private readonly List<HardwareScrewHole> _screwHoles = [];

    /// <summary>Identificatore della scheda di ferramenta a cui appartiene la riga.</summary>
    public int HardwareSheetId { get; private set; }

    /// <summary>Identificatore della tipologia di apertura a cui si riferisce la riga.</summary>
    public int OpeningTypeId { get; private set; }

    /// <summary>Indice dell'anta di destinazione (1 = prima anta); null = tutte le ante.</summary>
    public int? SashIndex { get; private set; }

    /// <summary>Codice articolo (massimo 50 caratteri, obbligatorio).</summary>
    public string ArticleCode { get; private set; } = null!;

    /// <summary>Descrizione (massimo 200 caratteri).</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Fianco della ferramenta.</summary>
    public HardwarePlacement Side { get; private set; }

    /// <summary>Riferimento del fianco.</summary>
    public HardwarePlacement Reference { get; private set; }

    /// <summary>Posizione in millimetri.</summary>
    public decimal PositionMm { get; private set; }

    /// <summary>Prima lunghezza in millimetri (opzionale).</summary>
    public decimal? Length1Mm { get; private set; }

    /// <summary>Seconda lunghezza in millimetri (opzionale).</summary>
    public decimal? Length2Mm { get; private set; }

    /// <summary>Sede di montaggio.</summary>
    public HardwareSeat Seat { get; private set; }

    /// <summary>Lavorazione associata (massimo 100 caratteri, opzionale).</summary>
    public string? Machining { get; private set; }

    /// <summary>Sequenza di montaggio.</summary>
    public int Sequence { get; private set; }

    /// <summary>Altezza maniglia in millimetri (opzionale).</summary>
    public decimal? HandleHeightMm { get; private set; }

    /// <summary>Rasabilità primo lato in millimetri (opzionale).</summary>
    public decimal? TrimSide1Mm { get; private set; }

    /// <summary>Rasabilità secondo lato in millimetri (opzionale).</summary>
    public decimal? TrimSide2Mm { get; private set; }

    /// <summary>Posizioni dei nottolini in millimetri.</summary>
    public IReadOnlyList<decimal> LockingPinPositionsMm => _lockingPinPositionsMm.AsReadOnly();

    /// <summary>Fori per vite.</summary>
    public IReadOnlyCollection<HardwareScrewHole> ScrewHoles => _screwHoles.AsReadOnly();

    /// <summary>Costo unitario in euro (>= 0).</summary>
    public decimal Cost { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private HardwareSheetItem() { }

    /// <summary>
    /// Crea un nuovo articolo di ferramenta.
    /// </summary>
    /// <param name="openingTypeId">Identificatore della tipologia di apertura.</param>
    /// <param name="sashIndex">Indice dell'anta (1-based, opzionale).</param>
    /// <param name="articleCode">Codice articolo (obbligatorio, max 50).</param>
    /// <param name="description">Descrizione (max 200).</param>
    /// <param name="side">Fianco della ferramenta.</param>
    /// <param name="reference">Riferimento del fianco.</param>
    /// <param name="positionMm">Posizione in millimetri.</param>
    /// <param name="length1Mm">Prima lunghezza (opzionale).</param>
    /// <param name="length2Mm">Seconda lunghezza (opzionale).</param>
    /// <param name="seat">Sede di montaggio.</param>
    /// <param name="machining">Lavorazione associata (opzionale, max 100).</param>
    /// <param name="sequence">Sequenza di montaggio.</param>
    /// <param name="handleHeightMm">Altezza maniglia (opzionale).</param>
    /// <param name="trimSide1Mm">Rasabilità primo lato (opzionale).</param>
    /// <param name="trimSide2Mm">Rasabilità secondo lato (opzionale).</param>
    /// <param name="lockingPinPositionsMm">Posizioni dei nottolini in mm.</param>
    /// <param name="screwHoles">Fori per vite.</param>
    /// <param name="cost">Costo unitario in euro.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public HardwareSheetItem(
        int openingTypeId, int? sashIndex, string articleCode, string description,
        HardwarePlacement side, HardwarePlacement reference, decimal positionMm,
        decimal? length1Mm, decimal? length2Mm, HardwareSeat seat,
        string? machining, int sequence, decimal? handleHeightMm,
        decimal? trimSide1Mm, decimal? trimSide2Mm,
        IEnumerable<decimal> lockingPinPositionsMm, IEnumerable<HardwareScrewHole> screwHoles,
        decimal cost)
    {
        Update(openingTypeId, sashIndex, articleCode, description, side, reference, positionMm,
            length1Mm, length2Mm, seat, machining, sequence, handleHeightMm,
            trimSide1Mm, trimSide2Mm, lockingPinPositionsMm, screwHoles, cost);
    }

    /// <summary>
    /// Aggiorna i dati dell'articolo di ferramenta.
    /// </summary>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void Update(
        int openingTypeId, int? sashIndex, string articleCode, string description,
        HardwarePlacement side, HardwarePlacement reference, decimal positionMm,
        decimal? length1Mm, decimal? length2Mm, HardwareSeat seat,
        string? machining, int sequence, decimal? handleHeightMm,
        decimal? trimSide1Mm, decimal? trimSide2Mm,
        IEnumerable<decimal> lockingPinPositionsMm, IEnumerable<HardwareScrewHole> screwHoles,
        decimal cost)
    {
        if (openingTypeId <= 0)
            throw new DomainException("L'identificatore della tipologia di apertura deve essere positivo.");
        if (sashIndex.HasValue && sashIndex.Value < 1)
            throw new DomainException("L'indice dell'anta deve essere almeno 1.");
        if (string.IsNullOrWhiteSpace(articleCode))
            throw new DomainException("Il codice articolo è obbligatorio.");
        articleCode = articleCode.Trim();
        if (articleCode.Length > 50)
            throw new DomainException($"Il codice articolo '{articleCode}' non può superare 50 caratteri.");
        description = description?.Trim() ?? "";
        if (description.Length > 200)
            throw new DomainException($"La descrizione dell'articolo '{articleCode}' non può superare 200 caratteri.");
        if (positionMm < 0)
            throw new DomainException($"La posizione dell'articolo '{articleCode}' non può essere negativa.");
        if (length1Mm.HasValue && length1Mm.Value < 0)
            throw new DomainException($"La lunghezza 1 dell'articolo '{articleCode}' non può essere negativa.");
        if (length2Mm.HasValue && length2Mm.Value < 0)
            throw new DomainException($"La lunghezza 2 dell'articolo '{articleCode}' non può essere negativa.");
        if (handleHeightMm.HasValue && handleHeightMm.Value < 0)
            throw new DomainException($"L'altezza maniglia dell'articolo '{articleCode}' non può essere negativa.");
        if (trimSide1Mm.HasValue && trimSide1Mm.Value < 0)
            throw new DomainException($"La rasabilità lato 1 dell'articolo '{articleCode}' non può essere negativa.");
        if (trimSide2Mm.HasValue && trimSide2Mm.Value < 0)
            throw new DomainException($"La rasabilità lato 2 dell'articolo '{articleCode}' non può essere negativa.");
        if (sequence < 0)
            throw new DomainException($"La sequenza dell'articolo '{articleCode}' non può essere negativa.");
        if (cost < 0)
            throw new DomainException($"Il costo dell'articolo '{articleCode}' non può essere negativo.");
        machining = machining?.Trim();
        if (string.IsNullOrEmpty(machining))
            machining = null;
        else if (machining.Length > 100)
            throw new DomainException($"La lavorazione dell'articolo '{articleCode}' non può superare 100 caratteri.");

        OpeningTypeId = openingTypeId;
        SashIndex = sashIndex;
        ArticleCode = articleCode;
        Description = description;
        Side = side;
        Reference = reference;
        PositionMm = positionMm;
        Length1Mm = length1Mm;
        Length2Mm = length2Mm;
        Seat = seat;
        Machining = machining;
        Sequence = sequence;
        HandleHeightMm = handleHeightMm;
        TrimSide1Mm = trimSide1Mm;
        TrimSide2Mm = trimSide2Mm;
        Cost = cost;

        _lockingPinPositionsMm.Clear();
        _lockingPinPositionsMm.AddRange(lockingPinPositionsMm);

        _screwHoles.Clear();
        _screwHoles.AddRange(screwHoles);
    }
}
