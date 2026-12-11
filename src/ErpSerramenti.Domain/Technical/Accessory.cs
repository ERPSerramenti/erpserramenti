using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Accessorio per serramenti con modalità di calcolo della quantità configurabile.
/// </summary>
public class Accessory : Entity
{
    /// <summary>Codice dell'accessorio (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome dell'accessorio (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Categoria dell'accessorio.</summary>
    public AccessoryCategory Category { get; private set; }

    /// <summary>Modalità di calcolo della quantità.</summary>
    public QuantityMode QuantityMode { get; private set; }

    /// <summary>Quantità fissa (usata quando QuantityMode è Fixed o PerSash).</summary>
    public decimal FixedQuantity { get; private set; }

    /// <summary>Identificatore dell'articolo di costo collegato (opzionale).</summary>
    public int? ArticleId { get; private set; }

    /// <summary>Indica se l'accessorio è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Origine della larghezza dell'accessorio (larghezza finestra, altezza finestra o valore fisso).</summary>
    public AccessoryDimensionSource WidthSource { get; private set; } = AccessoryDimensionSource.WindowWidth;

    /// <summary>Origine dell'altezza dell'accessorio (larghezza finestra, altezza finestra o valore fisso).</summary>
    public AccessoryDimensionSource HeightSource { get; private set; } = AccessoryDimensionSource.WindowHeight;

    /// <summary>Correzione in mm se la sorgente è la finestra, valore della misura in mm se la sorgente è Fixed.</summary>
    public decimal WidthCorrectionMm { get; private set; }

    /// <summary>Correzione in mm se la sorgente è la finestra, valore della misura in mm se la sorgente è Fixed.</summary>
    public decimal HeightCorrectionMm { get; private set; }

    /// <summary>Profondità dell'accessorio in millimetri (es. davanzale da 250 mm).</summary>
    public decimal? DepthMm { get; private set; }

    /// <summary>Costruttore privato per EF Core.</summary>
    private Accessory() { }

    /// <summary>
    /// Crea un nuovo accessorio.
    /// </summary>
    /// <param name="code">Codice dell'accessorio.</param>
    /// <param name="name">Nome dell'accessorio.</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public Accessory(string code, string name, AccessoryCategory category)
    {
        Update(code, name, category);
        QuantityMode = QuantityMode.Fixed;
        FixedQuantity = 1m;
        IsActive = true;
    }

    /// <summary>
    /// Aggiorna i dati dell'accessorio.
    /// </summary>
    /// <param name="code">Codice dell'accessorio (massimo 20 caratteri).</param>
    /// <param name="name">Nome dell'accessorio (massimo 100 caratteri).</param>
    /// <param name="category">Categoria dell'accessorio.</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name, AccessoryCategory category)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice dell'accessorio è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new DomainException("Il codice dell'accessorio non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome dell'accessorio è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new DomainException("Il nome dell'accessorio non può superare 100 caratteri.");
        Code = code;
        Name = name;
        Category = category;
    }

    /// <summary>
    /// Imposta la modalità di calcolo della quantità.
    /// </summary>
    /// <param name="mode">Modalità di calcolo.</param>
    /// <param name="fixedQuantity">Quantità fissa (richiesta se mode è Fixed o PerSash, deve essere positiva).</param>
    /// <exception cref="Domain.Common.DomainException">Se la modalità è Fixed o PerSash e la quantità non è positiva.</exception>
    public void SetQuantity(QuantityMode mode, decimal fixedQuantity)
    {
        if ((mode == QuantityMode.Fixed || mode == QuantityMode.PerSash) && fixedQuantity <= 0)
            throw new DomainException("La quantità fissa deve essere maggiore di zero.");
        QuantityMode = mode;
        FixedQuantity = fixedQuantity;
    }

    /// <summary>
    /// Imposta l'articolo di costo collegato.
    /// </summary>
    /// <param name="articleId">Identificatore dell'articolo (null per nessuno).</param>
    public void SetArticle(int? articleId)
    {
        ArticleId = articleId;
    }

    /// <summary>
    /// Imposta le origini delle misure, i valori/correzioni e la profondità dell'accessorio.
    /// </summary>
    /// <param name="widthSource">Origine della larghezza (larghezza finestra, altezza finestra o valore fisso).</param>
    /// <param name="widthValueMm">Correzione in mm se la sorgente è la finestra, valore fisso in mm se la sorgente è Fixed.</param>
    /// <param name="heightSource">Origine dell'altezza (larghezza finestra, altezza finestra o valore fisso).</param>
    /// <param name="heightValueMm">Correzione in mm se la sorgente è la finestra, valore fisso in mm se la sorgente è Fixed.</param>
    /// <param name="depthMm">Profondità dell'accessorio in millimetri (null, oppure tra 1 e 2000).</param>
    /// <exception cref="Domain.Common.DomainException">Se le misure o la profondità non sono valide.</exception>
    public void SetDimensions(AccessoryDimensionSource widthSource, decimal widthValueMm,
                              AccessoryDimensionSource heightSource, decimal heightValueMm,
                              decimal? depthMm)
    {
        ValidateDimension(widthSource, widthValueMm);
        ValidateDimension(heightSource, heightValueMm);
        if (depthMm.HasValue && (depthMm.Value <= 0m || depthMm.Value > 2000m))
            throw new DomainException("La profondità deve essere tra 1 e 2000 mm.");
        WidthSource = widthSource;
        WidthCorrectionMm = widthValueMm;
        HeightSource = heightSource;
        HeightCorrectionMm = heightValueMm;
        DepthMm = depthMm;
    }

    /// <summary>
    /// Calcola le misure dell'accessorio in base alle origini configurate e alle dimensioni della finestra.
    /// </summary>
    /// <param name="widthMm">Larghezza della finestra in millimetri.</param>
    /// <param name="heightMm">Altezza della finestra in millimetri.</param>
    /// <returns>Le misure dell'accessorio calcolate.</returns>
    /// <exception cref="Domain.Common.DomainException">Se con le impostazioni la misura risulta zero o negativa.</exception>
    public AccessorySize SizeFor(int widthMm, int heightMm)
    {
        decimal w = Resolve(WidthSource, WidthCorrectionMm, widthMm, heightMm);
        decimal h = Resolve(HeightSource, HeightCorrectionMm, widthMm, heightMm);
        if (w <= 0m || h <= 0m)
            throw new DomainException("Con le correzioni impostate la misura dell'accessorio diventa zero o negativa.");
        return new AccessorySize(w, h, DepthMm);
    }

    /// <summary>
    /// Attiva l'accessorio.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Disattiva l'accessorio.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Restituisce l'unità di misura in base alla modalità di quantità.
    /// </summary>
    public string QuantityUnit => QuantityMode switch
    {
        QuantityMode.Fixed => "pz",
        QuantityMode.PerSash => "pz",
        QuantityMode.PerimeterMeters => "m",
        QuantityMode.WidthMeters => "m",
        QuantityMode.HeightMeters => "m",
        QuantityMode.AreaSquareMeters => "m²",
        QuantityMode.ThreeSidesMeters => "m",
        QuantityMode.FourSidesMeters => "m",
        _ => "pz"
    };

    /// <summary>
    /// Costo per unità dell'accessorio (€ al pezzo, al metro lineare o al metro quadro).
    /// </summary>
    public decimal CostAmount { get; private set; }

    /// <summary>
    /// Unità di misura del costo dell'accessorio, indipendente dalla modalità di quantità.
    /// </summary>
    public CostUnit CostUnit { get; private set; } = CostUnit.PerPiece;

    /// <summary>
    /// Imposta l'unità di costo e il costo per unità dell'accessorio.
    /// </summary>
    /// <param name="costUnit">L'unità di misura del costo (deve essere <see cref="CostUnit.PerPiece"/>, <see cref="CostUnit.PerMeter"/> o <see cref="CostUnit.PerSquareMeter"/>).</param>
    /// <param name="costAmount">Il costo per unità in euro (da 0 a 1.000.000).</param>
    /// <exception cref="DomainException">Se l'unità non è ammessa o il costo è fuori intervallo.</exception>
    public void SetCost(CostUnit costUnit, decimal costAmount)
    {
        if (costUnit is not (CostUnit.PerPiece or CostUnit.PerMeter or CostUnit.PerSquareMeter))
            throw new DomainException("Il prezzo dell'accessorio si calcola al metro lineare, al metro quadro o al pezzo.");

        if (costAmount < 0 || costAmount > 1_000_000m)
            throw new DomainException("Il costo dell'accessorio deve essere tra 0 e 1.000.000 €.");

        CostUnit = costUnit;
        CostAmount = costAmount;
    }

    /// <summary>
    /// Calcola la quantità pagabile e il totale per un accessorio su una finestra data.
    /// </summary>
    /// <param name="widthMm">Larghezza della finestra in millimetri.</param>
    /// <param name="heightMm">Altezza della finestra in millimetri.</param>
    /// <param name="sashCount">Numero di ante della finestra.</param>
    /// <returns>Una tupla con la quantità pagabile e il totale in euro.</returns>
    public (decimal Quantity, decimal Total) CostFor(int widthMm, int heightMm, int sashCount)
    {
        var size = SizeFor(widthMm, heightMm);

        decimal pieces = QuantityMode is QuantityMode.Fixed or QuantityMode.PerSash
            ? QuantityFor(widthMm, heightMm, sashCount)
            : 1;

        decimal quantity = CostUnit switch
        {
            CostUnit.PerPiece => pieces,
            // Coprifili: si pagano i metri di tutti i lati
            CostUnit.PerMeter when QuantityMode is QuantityMode.ThreeSidesMeters or QuantityMode.FourSidesMeters
                => QuantityFor(widthMm, heightMm, sashCount),
            CostUnit.PerMeter => pieces * size.WidthMm / 1000m,
            CostUnit.PerSquareMeter => pieces * size.WidthMm * size.HeightMm / 1_000_000m,
            _ => pieces
        };

        quantity = Math.Round(quantity, 4, MidpointRounding.AwayFromZero);
        decimal total = Math.Round(quantity * CostAmount, 2, MidpointRounding.AwayFromZero);

        return (quantity, total);
    }

    /// <summary>
    /// Calcola la quantità per un dato modo di misurazione.
    /// </summary>
    public decimal QuantityFor(int widthMm, int heightMm, int sashCount = 0)
    {
        AccessorySize size = SizeFor(widthMm, heightMm);
        decimal result = QuantityMode switch
        {
            QuantityMode.Fixed => FixedQuantity,
            QuantityMode.PerimeterMeters => 2m * (size.WidthMm + size.HeightMm) / 1000m,
            QuantityMode.WidthMeters => size.WidthMm / 1000m,
            QuantityMode.HeightMeters => size.HeightMm / 1000m,
            QuantityMode.AreaSquareMeters => size.WidthMm * size.HeightMm / 1_000_000m,
            QuantityMode.PerSash => FixedQuantity * Math.Max(sashCount, 0),
            QuantityMode.ThreeSidesMeters => (2m * size.HeightMm + size.WidthMm) / 1000m,
            QuantityMode.FourSidesMeters => 2m * (size.WidthMm + size.HeightMm) / 1000m,
            _ => throw new DomainException("Modalità di quantità non riconosciuta.")
        };
        return Math.Round(result, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Restituisce i pezzi da tagliare per i coprifili (3 o 4 lati).
    /// Lista vuota se la modalità non è ThreeSidesMeters o FourSidesMeters.
    /// </summary>
    public IReadOnlyList<(int Pieces, decimal LengthMm)> TrimPieces(int widthMm, int heightMm)
    {
        if (QuantityMode is not (QuantityMode.ThreeSidesMeters or QuantityMode.FourSidesMeters))
            return Array.Empty<(int, decimal)>();

        var size = SizeFor(widthMm, heightMm);
        var pieces = new List<(int Pieces, decimal LengthMm)>
        {
            (2, size.HeightMm)
        };

        if (QuantityMode == QuantityMode.FourSidesMeters)
            pieces.Add((2, size.WidthMm));
        else
            pieces.Add((1, size.WidthMm));

        return pieces;
    }

    /// <summary>
    /// Valida il valore di una misura in base all'origine selezionata.
    /// </summary>
    /// <param name="source">Origine della misura.</param>
    /// <param name="value">Correzione in mm (se finestra) o valore fisso in mm.</param>
    /// <exception cref="Domain.Common.DomainException">Se il valore non è valido per l'origine indicata.</exception>
    private static void ValidateDimension(AccessoryDimensionSource source, decimal value)
    {
        if (source == AccessoryDimensionSource.Fixed)
        {
            if (value < 1m || value > 10000m)
                throw new DomainException("La misura fissa deve essere tra 1 e 10000 mm.");
        }
        else
        {
            if (value < -500m || value > 500m)
                throw new DomainException("La correzione di misura deve essere tra -500 e +500 mm.");
        }
    }

    /// <summary>
    /// Risolve il valore effettivo di una misura in base all'origine configurata.
    /// </summary>
    /// <param name="source">Origine della misura.</param>
    /// <param name="value">Correzione in mm o valore fisso in mm.</param>
    /// <param name="windowWidthMm">Larghezza della finestra in millimetri.</param>
    /// <param name="windowHeightMm">Altezza della finestra in millimetri.</param>
    /// <returns>Il valore risolto della misura in millimetri.</returns>
    /// <exception cref="Domain.Common.DomainException">Se l'origine non è riconosciuta.</exception>
    private static decimal Resolve(AccessoryDimensionSource source, decimal value, int windowWidthMm, int windowHeightMm)
        => source switch
        {
            AccessoryDimensionSource.WindowWidth => windowWidthMm + value,
            AccessoryDimensionSource.WindowHeight => windowHeightMm + value,
            AccessoryDimensionSource.Fixed => value,
            _ => throw new DomainException("Origine della misura non riconosciuta.")
        };
}
