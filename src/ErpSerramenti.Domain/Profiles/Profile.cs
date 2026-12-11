using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Profilo all'interno di un sistema di profili.
/// </summary>
public class Profile : Entity
{
    private const int MaxSectionFileSize = 20 * 1024 * 1024; // 20 MB

    /// <summary>Costruttore senza parametri richiesto da EF Core.</summary>
    private Profile()
    {
        Dimensions = ProfileDimensions.Empty;
        BarLengthMm = 6000;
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

        SystemId = systemId;
        Code = NormalizeCode(code);
        Description = ValidateDescription(description);
        Role = role;
        Dimensions = ProfileDimensions.Empty;
        BarLengthMm = 6000;
        IsActive = true;
    }

    /// <summary>Identificatore del sistema di profili a cui appartiene.</summary>
    public int SystemId { get; private set; }

    /// <summary>Codice del profilo.</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Descrizione del profilo.</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Ruolo del profilo nel serramento.</summary>
    public ProfileRole Role { get; private set; }

    /// <summary>Quote dimensionali del profilo.</summary>
    public ProfileDimensions Dimensions { get; private set; } = null!;

    /// <summary>Peso in chilogrammi per metro lineare.</summary>
    public decimal WeightKgPerMeter { get; private set; }

    /// <summary>Lunghezza della barra in millimetri.</summary>
    public int BarLengthMm { get; private set; }

    /// <summary>Maggiorazione di saldatura per estremità in millimetri.</summary>
    public decimal WeldAllowanceMm { get; private set; }

    /// <summary>Giunzione degli angoli quando il profilo fa da telaio o da anta (45° o 90°).</summary>
    public CornerJoint CornerJoint { get; private set; } = CornerJoint.Miter45;

    /// <summary>Imposta la giunzione degli angoli del profilo.</summary>
    /// <param name="cornerJoint">La giunzione da applicare.</param>
    /// <exception cref="DomainException">Se la giunzione non è un valore definito dell'enum.</exception>
    public void SetCornerJoint(CornerJoint cornerJoint)
    {
        if (!Enum.IsDefined(cornerJoint))
        {
            throw new DomainException("Giunzione degli angoli non valida.");
        }

        CornerJoint = cornerJoint;
    }

    /// <summary>Nome del file della sezione.</summary>
    public string? SectionFileName { get; private set; }

    /// <summary>Contenuto binario del file della sezione.</summary>
    public byte[]? SectionFile { get; private set; }

    /// <summary>Contorno della sezione (SVG path o testo).</summary>
    public string? SectionOutline { get; private set; }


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
        Code = NormalizeCode(code);
        Description = ValidateDescription(description);
        Role = role;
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
        Dimensions = dimensions;
    }


    /// <summary>
    /// Imposta il peso per metro lineare.
    /// </summary>
    /// <param name="weightKgPerMeter">Peso in kg/m (deve essere >= 0).</param>
    /// <exception cref="DomainException">Se il peso è negativo.</exception>
    public void SetWeight(decimal weightKgPerMeter)
    {
        if (weightKgPerMeter < 0)
            throw new DomainException("Il peso per metro non può essere negativo.");
        WeightKgPerMeter = weightKgPerMeter;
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

        BarLengthMm = barLengthMm;
        WeldAllowanceMm = weldAllowanceMm;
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

        SectionFileName = trimmedName;
        SectionFile = content;
        SectionOutline = NormalizeOptional(outline);
    }

    /// <summary>
    /// Rimuove il file della sezione.
    /// </summary>
    public void RemoveSection()
    {
        SectionFileName = null;
        SectionFile = null;
        SectionOutline = null;
    }

    /// <summary>
    /// Attiva il profilo.
    /// </summary>
    /// <summary>Anta: distanza in mm del canale ferramenta dall'esterno dell'anta (di solito 20).</summary>
    public decimal? HardwareChannelMm { get; private set; }

    /// <summary>Telaio: misura in mm della battuta interna, dove vanno cerniere e incontri.</summary>
    public decimal? FrameInnerRebateMm { get; private set; }

    /// <summary>Anta: sormonto centrale in mm, quando due ante si chiudono una sull'altra senza piantone.</summary>
    public decimal? MeetingOverlapMm { get; private set; }

    /// <summary>
    /// Imposta il sormonto centrale dell'anta.
    /// </summary>
    /// <param name="meetingOverlapMm">Sormonto centrale in mm, null se non usato.</param>
    /// <exception cref="DomainException">Se la misura è negativa.</exception>
    public void SetMeetingOverlap(decimal? meetingOverlapMm)
    {
        if (meetingOverlapMm < 0)
            throw new DomainException("Il sormonto centrale non può essere negativo.");
        MeetingOverlapMm = meetingOverlapMm;
    }

    /// <summary>
    /// Imposta le quote di riferimento per posizionare la ferramenta.
    /// </summary>
    /// <param name="hardwareChannelMm">Canale ferramenta dell'anta in mm, null se non usato.</param>
    /// <param name="frameInnerRebateMm">Battuta interna del telaio in mm, null se non usata.</param>
    /// <exception cref="DomainException">Se una misura è negativa.</exception>
    public void SetHardwareReferences(decimal? hardwareChannelMm, decimal? frameInnerRebateMm)
    {
        if (hardwareChannelMm < 0)
            throw new DomainException("Il canale ferramenta non può essere negativo.");
        if (frameInnerRebateMm < 0)
            throw new DomainException("La battuta interna del telaio non può essere negativa.");
        HardwareChannelMm = hardwareChannelMm;
        FrameInnerRebateMm = frameInnerRebateMm;
    }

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

        return Math.Round(lengthMm / 1000m * WeightKgPerMeter, 4, MidpointRounding.AwayFromZero);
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
