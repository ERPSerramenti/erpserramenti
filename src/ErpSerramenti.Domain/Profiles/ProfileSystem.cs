using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Profiles;

/// <summary>
/// Sistema di profili offerto da un produttore.
/// </summary>
public class ProfileSystem : Entity
{
    private int _manufacturerId;
    private string _name = null!;
    private ProfileMaterial _material;
    private string? _notes;

    /// <summary>Costruttore senza parametri richiesto da EF Core.</summary>
    private ProfileSystem() { }

    /// <summary>
    /// Crea un nuovo sistema di profili.
    /// </summary>
    /// <param name="manufacturerId">Identificatore del produttore (deve essere positivo).</param>
    /// <param name="name">Nome del sistema (obbligatorio, max 100 caratteri).</param>
    /// <param name="material">Materiale del sistema.</param>
    /// <exception cref="DomainException">Se il produttore non è valido o il nome non è valido.</exception>
    public ProfileSystem(int manufacturerId, string name, ProfileMaterial material)
    {
        if (manufacturerId <= 0)
            throw new DomainException("L'identificatore del produttore deve essere positivo.");

        _manufacturerId = manufacturerId;
        _name = ValidateName(name);
        _material = material;
        IsActive = true;
    }

    /// <summary>Identificatore del soggetto produttore.</summary>
    public int ManufacturerId
    {
        get => _manufacturerId;
        private set => _manufacturerId = value;
    }

    /// <summary>Nome del sistema di profili.</summary>
    public string Name
    {
        get => _name;
        private set => _name = value;
    }

    /// <summary>Materiale del sistema.</summary>
    public ProfileMaterial Material
    {
        get => _material;
        private set => _material = value;
    }

    /// <summary>Note libere sul sistema.</summary>
    public string? Notes
    {
        get => _notes;
        private set => _notes = value;
    }

    /// <summary>Indica se il sistema è attivo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Aggiorna i dati del sistema di profili.
    /// </summary>
    /// <param name="manufacturerId">Nuovo identificatore del produttore.</param>
    /// <param name="name">Nuovo nome.</param>
    /// <param name="material">Nuovo materiale.</param>
    /// <param name="notes">Nuove note (opzionali).</param>
    public void Update(int manufacturerId, string name, ProfileMaterial material, string? notes)
    {
        if (manufacturerId <= 0)
            throw new DomainException("L'identificatore del produttore deve essere positivo.");

        _manufacturerId = manufacturerId;
        _name = ValidateName(name);
        _material = material;
        _notes = NormalizeOptional(notes);
    }

    /// <summary>
    /// Attiva il sistema di profili.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il sistema di profili.
    /// </summary>
    public void Deactivate() => IsActive = false;

    private static string ValidateName(string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            throw new DomainException("Il nome del sistema è obbligatorio.");
        if (trimmed.Length > 100)
            throw new DomainException("Il nome del sistema non può superare 100 caratteri.");
        return trimmed;
    }

    private static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }
}
