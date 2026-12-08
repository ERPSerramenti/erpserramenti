using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Vetro o vetrocamera nel catalogo.
/// </summary>
public class Glass : Entity
{
    /// <summary>Costruttore vuoto per EF Core.</summary>
    private Glass() { }

    /// <summary>
    /// Crea un nuovo vetro.
    /// </summary>
    /// <param name="code">Codice vetro (max 30).</param>
    /// <param name="description">Descrizione (max 200).</param>
    /// <param name="thicknessMm">Spessore in millimetri (> 0 e ≤ 100).</param>
    /// <exception cref="DomainException">Se i dati non sono validi.</exception>
    public Glass(string code, string description, decimal thicknessMm)
    {
        Update(code, description, thicknessMm, null, false);
        IsActive = true;
    }

    /// <summary>Identificativo del fornitore del vetro.</summary>
    public int? ManufacturerId { get; private set; }

    /// <summary>Codice vetro (max 30).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Descrizione (max 200).</summary>
    public string Description { get; private set; } = null!;

    /// <summary>Spessore del vetro in millimetri (> 0 e ≤ 100).</summary>
    public decimal ThicknessMm { get; private set; }

    /// <summary>Valore Ug in W/m²K (0–6).</summary>
    public decimal? Ug { get; private set; }

    /// <summary>Fattore solare G (0–1).</summary>
    public decimal? G { get; private set; }

    /// <summary>Riduzione acustica Rw in dB (0–60).</summary>
    public int? Rw { get; private set; }

    /// <summary>Indica se si tratta di un vetrocamera.</summary>
    public bool IsInsulatedUnit { get; private set; }

    /// <summary>Composizione del vetrocamera (es. "4-16-4 BE argon", max 100).</summary>
    public string? Composition { get; private set; }

    /// <summary>Indica se il vetro è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Aggiorna i dati principali del vetro.
    /// </summary>
    /// <param name="code">Nuovo codice.</param>
    /// <param name="description">Nuova descrizione.</param>
    /// <param name="thicknessMm">Nuovo spessore in mm.</param>
    /// <param name="composition">Nuova composizione (opzionale).</param>
    /// <param name="isInsulatedUnit">True se vetrocamera.</param>
    /// <exception cref="DomainException">Se i dati non sono validi.</exception>
    public void Update(string code, string description, decimal thicknessMm, string? composition, bool isInsulatedUnit)
    {
        Code = ValidateCode(code);
        Description = ValidateDescription(description);
        ThicknessMm = ValidateThickness(thicknessMm);
        Composition = ValidateComposition(composition);
        IsInsulatedUnit = isInsulatedUnit;
    }

    /// <summary>
    /// Imposta i valori di prestazione del vetro.
    /// </summary>
    /// <param name="ug">Valore Ug in W/m²K (0–6).</param>
    /// <param name="g">Fattore solare G (0–1).</param>
    /// <param name="rw">Riduzione acustica Rw in dB (0–60).</param>
    /// <exception cref="DomainException">Se i valori sono fuori intervallo.</exception>
    public void SetPerformance(decimal? ug, decimal? g, int? rw)
    {
        if (ug is < 0m or > 6m)
        {
            throw new DomainException("Il valore Ug deve essere compreso tra 0 e 6 W/m²K.");
        }

        if (g is < 0m or > 1m)
        {
            throw new DomainException("Il fattore solare G deve essere compreso tra 0 e 1.");
        }

        if (rw is < 0 or > 60)
        {
            throw new DomainException("La riduzione acustica Rw deve essere compresa tra 0 e 60 dB.");
        }

        Ug = ug;
        G = g;
        Rw = rw;
    }

    /// <summary>
    /// Imposta il fornitore del vetro.
    /// </summary>
    /// <param name="manufacturerId">Identificativo del fornitore (opzionale).</param>
    public void SetManufacturer(int? manufacturerId)
    {
        ManufacturerId = manufacturerId;
    }

    /// <summary>
    /// Attiva il vetro.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il vetro.
    /// </summary>
    public void Deactivate() => IsActive = false;

    private static string ValidateCode(string? code)
    {
        if (code is null)
        {
            throw new DomainException("Il codice vetro è obbligatorio.");
        }

        code = code.Trim().ToUpperInvariant();
        if (code.Length == 0)
        {
            throw new DomainException("Il codice vetro è obbligatorio.");
        }

        if (code.Length > 30)
        {
            throw new DomainException("Il codice vetro non può superare 30 caratteri.");
        }

        return code;
    }

    private static string ValidateDescription(string? description)
    {
        if (description is null)
        {
            throw new DomainException("La descrizione del vetro è obbligatoria.");
        }

        description = description.Trim();
        if (description.Length == 0)
        {
            throw new DomainException("La descrizione del vetro è obbligatoria.");
        }

        if (description.Length > 200)
        {
            throw new DomainException("La descrizione del vetro non può superare 200 caratteri.");
        }

        return description;
    }

    private static decimal ValidateThickness(decimal thicknessMm)
    {
        if (thicknessMm <= 0m)
        {
            throw new DomainException("Lo spessore del vetro deve essere maggiore di zero.");
        }

        if (thicknessMm > 100m)
        {
            throw new DomainException("Lo spessore del vetro non può superare 100 mm.");
        }

        return thicknessMm;
    }

    private static string? ValidateComposition(string? composition)
    {
        if (composition is null)
        {
            return null;
        }

        composition = composition.Trim();
        if (composition.Length == 0)
        {
            return null;
        }

        if (composition.Length > 100)
        {
            throw new DomainException("La composizione non può superare 100 caratteri.");
        }

        return composition;
    }
}
