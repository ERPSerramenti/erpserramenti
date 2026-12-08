using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Profilo all'interno di un sistema di profili.
/// </summary>
public class Profile : Entity
{
    private const int MaxSectionFileSize = 20 * 1024 * 1024; // 20 MB

    private int _systemId;
    private string _code = null!;
    private string _description = null!;
    private ProfileRole _role;
    private ProfileDimensions _dimensions;
    private decimal _weightKgPerMeter;
    private int _barLengthMm;
    private decimal _weldAllowanceMm;
    private string? _sectionFileName;
    private byte[]? _sectionFile;
    private string? _sectionOutline;

    /// <summary>Costruttore senza parametri richiesto da EF Core.</summary>
    private Profile()
    {
        _dimensions = ProfileDimensions.Empty;
        _barLengthMm = 6000;
    }

    /// <summary>
    /// Crea un nuovo profilo.
    /// </summary>
    /// <param name="systemId">Identificatore del sistema di profili (deve essere positivo).</param>
    /// <param name="code">Codice del profilo (obbligatorio, max 30 caratteri).</param>
    /// <param name="description">Descrizione (obbligatoria, max 200 caratteri).</param>
    /// <param name="role">Ruolo del profilo.</param>
    /// <exception cref="DomainException">Se il sistema non è valido o i campi non sono validi.</exception>
    public Profile(int systemId, string code, string description, ProfileRole role)
    {
        if (systemId <= 0)
            throw new DomainException("L'identificatore del sistema è obbligatorio.");

        _systemId = systemId;
        _code = NormalizeCode(code);
        _description = ValidateDescription(description);
        _role = role;
        _dimensions = ProfileDimensions.Empty;
        _barLengthMm = 6000;
        IsActive = true;
    }

    /// <summary>Identificatore del sistema di profili a cui appartiene.</summary>
    public int SystemId
    {
        get => _systemId;
        private set => _systemId = value;
    }

    /// <summary>Codice del profilo.</summary>
    public string Code
    {
        get => _code;
        private set => _code = value;
    }

    /// <summary>Descrizione del profilo.</summary>
    public string Description
    {
        get => _description;
        private set => _description = value;
    }

    /// <summary>Ruolo del profilo nel serramento.</summary>
    public ProfileRole Role
    {
        get => _role;
        private set => _role = value;
    }

    /// <summary>Quote dimensionali del profilo.</summary>
    public ProfileDimensions Dimensions
    {
        get => _dimensions;
        private set => _dimensions = value;
    }

    /// <summary>Peso in chilogrammi per metro lineare.</summary>
    public decimal WeightKgPerMeter
    {
        get => _weightKgPerMeter;
        private set => _weightKgPerMeter = value;
    }

    /// <summary>Lunghezza della barra in millimetri.</summary>
    public int BarLengthMm
    {
        get => _barLengthMm;
        private set => _barLengthMm = value;
    }

    /// <summary>Maggiorazione di saldatura per estremità in millimetri.</summary>
    public decimal WeldAllowanceMm
    {
        get => _weldAllowanceMm;
        private set => _weldAllowanceMm = value;
    }

    /// <summary>Nome del file della sezione.</summary>
    public string? SectionFileName
    {
        get => _sectionFileName;
        private set => _sectionFileName = value;
    }

    /// <summary>Contenuto binario del file della sezione.</summary>
    public byte[]? SectionFile
    {
        get => _sectionFile;
        private set => _sectionFile = value;
    }

    /// <summary>Contorno della sezione (SVG path o testo).</summary>
    public string? SectionOutline
    {
        get => _sectionOutline;
        private set => _sectionOutline = value;
    }

    /// <summary>Indica se l'utente ha confermato le quote lette dal disegno.</summary>
    public bool DimensionsConfirmed { get; private set; }

    /// <summary>Indica se il profilo è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Aggiorna i dati del profilo.
    /// </summary>
    /// <param name="code">Nuovo codice.</param>
    /// <param name="description">Nuova descrizione.</param>
    /// <param name="role">Nuovo ruolo.</param>
    public void Update(string code, string description, ProfileRole role)
    {
        _code = NormalizeCode(code);
        _description = ValidateDescription(description);
        _role = role;
    }

    /// <summary>
    /// Imposta le quote dimensionali del profilo.
    /// </summary>
    /// <param name="dimensions">Le nuove quote dimensionali.</param>
    /// <exception cref="DomainException">Se le quote non sono valide.</exception>
    public void SetDimensions(ProfileDimensions dimensions)
    {
        ArgumentNullException.ThrowIfNull(dimensions);
        dimensions.Validate();
        _dimensions = dimensions;
        DimensionsConfirmed = false;
    }

    /// <summary>
    /// Conferma le quote dimensionali lette dal disegno.
    /// </summary>
    public void ConfirmDimensions() => DimensionsConfirmed = true;

    /// <summary>
    /// Imposta il peso per metro lineare.
    /// </summary>
    /// <param name="weightKgPerMeter">Peso in kg/m (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se il peso è negativo.</exception>
    public void SetWeight(decimal weightKgPerMeter)
    {
        if (weightKgPerMeter < 0)
            throw new DomainException("Il peso per metro non può essere negativo.");
        _weightKgPerMeter = weightKgPerMeter;
    }

    /// <summary>
    /// Imposta la lunghezza barra e la maggiorazione di saldatura.
    /// </summary>
    /// <param name="barLengthMm">Lunghezza barra in mm (tra 1000 e 12000).</param>
    /// <param name="weldAllowanceMm">Maggiorazione di saldatura in mm (tra 0 e 20).</param>
    /// <exception cref="DomainException">Se i valori sono fuori intervallo.</exception>
    public void SetBar(int barLengthMm, decimal weldAllowanceMm)
    {
        if (barLengthMm < 1000 || barLengthMm > 12000)
            throw new DomainException("La lunghezza barra deve essere tra 1000 e 12000 mm.");
        if (weldAllowanceMm < 0 || weldAllowanceMm > 20)
            throw new DomainException("La maggiorazione di saldatura deve essere tra 0 e 20 mm.");

        _barLengthMm = barLengthMm;
        _weldAllowanceMm = weldAllowanceMm;
    }

    /// <summary>
    /// Allega il file della sezione del profilo.
    /// </summary>
    /// <param name="fileName">Nome del file (max 260 caratteri).</param>
    /// <param name="content">Contenuto binario (non vuoto, max 20 MB).</param>
    /// <param name="outline">Contorno della sezione (opzionale).</param>
    /// <exception cref="DomainException">Se il file non è valido.</exception>
    public void AttachSection(string fileName, byte[] content, string? outline)
    {
        var trimmedName = fileName?.Trim();
        if (string.IsNullOrEmpty(trimmedName))
            throw new DomainException("Il nome del file è obbligatorio.");
        if (trimmedName.Length > 260)
            throw new DomainException("Il nome del file non può superare 260 caratteri.");
        if (content is null || content.Length == 0)
            throw new DomainException("Il contenuto del file non può essere vuoto.");
        if (content.Length > MaxSectionFileSize)
            throw new DomainException("Il file della sezione non può superare 20 MB.");

        _sectionFileName = trimmedName;
        _sectionFile = content;
        _sectionOutline = NormalizeOptional(outline);
    }

    /// <summary>
    /// Rimuove il file della sezione.
    /// </summary>
    public void RemoveSection()
    {
        _sectionFileName = null;
        _sectionFile = null;
        _sectionOutline = null;
    }

    /// <summary>
    /// Attiva il profilo.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il profilo.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Calcola il peso del profilo per una data lunghezza.
    /// </summary>
    /// <param name="lengthMm">Lunghezza in millimetri.</param>
    /// <returns>Peso in kg arrotondato a 4 decimali.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Se la lunghezza è negativa.</exception>
    public decimal WeightForLength(int lengthMm)
    {
        if (lengthMm < 0)
            throw new ArgumentOutOfRangeException(nameof(lengthMm), "La lunghezza non può essere negativa.");

        return Math.Round(lengthMm / 1000m * _weightKgPerMeter, 4, MidpointRounding.AwayFromZero);
    }

    private static string NormalizeCode(string code)
    {
        var trimmed = code?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new DomainException("Il codice del profilo è obbligatorio.");
        if (trimmed.Length > 30)
            throw new DomainException("Il codice del profilo non può superare 30 caratteri.");
        return trimmed.ToUpperInvariant();
    }

    private static string ValidateDescription(string description)
    {
        var trimmed = description?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new DomainException("La descrizione del profilo è obbligatoria.");
        if (trimmed.Length > 200)
            throw new DomainException("La descrizione non può superare 200 caratteri.");
        return trimmed;
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
