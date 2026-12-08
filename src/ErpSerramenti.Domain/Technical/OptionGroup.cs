using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Gruppo di opzioni di configurazione (es. "Tipo maniglia", "Colore").
/// Rappresenta una domanda che deve essere risposta durante la configurazione del prodotto.
/// </summary>
public class OptionGroup : Entity
{
    private readonly List<OptionValue> _values = [];

    /// <summary>
    /// Codice univoco del gruppo (max 20 caratteri).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Descrizione del gruppo (max 100 caratteri).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Indica se la risposta al gruppo è obbligatoria.
    /// </summary>
    public bool IsRequired { get; private set; }

    /// <summary>
    /// Indica se il gruppo è attivo nel catalogo.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Valori disponibili per questo gruppo di opzioni.
    /// </summary>
    public IReadOnlyList<OptionValue> Values => _values.AsReadOnly();

    /// <summary>
    /// Costruttore per EF Core.
    /// </summary>
    private OptionGroup() { }

    /// <summary>
    /// Crea un nuovo gruppo di opzioni.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Descrizione (max 100 caratteri).</param>
    /// <param name="isRequired">Se la risposta è obbligatoria.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public OptionGroup(string code, string name, bool isRequired)
    {
        Update(code, name, isRequired);
    }

    /// <summary>
    /// Aggiorna i dati anagrafici del gruppo di opzioni.
    /// </summary>
    /// <param name="code">Nuovo codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nuova descrizione (max 100 caratteri).</param>
    /// <param name="isRequired">Se la risposta è obbligatoria.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void Update(string code, string name, bool isRequired)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedCode = code.Trim().ToUpperInvariant();
        var trimmedName = name.Trim();

        if (trimmedCode.Length > 20)
            throw new DomainException("Il codice non può superare 20 caratteri.");

        if (trimmedName.Length > 100)
            throw new DomainException("Il nome non può superare 100 caratteri.");

        Code = trimmedCode;
        Name = trimmedName;
        IsRequired = isRequired;
    }

    /// <summary>
    /// Aggiunge un nuovo valore al gruppo.
    /// </summary>
    /// <param name="code">Codice del valore (max 20 caratteri).</param>
    /// <param name="name">Descrizione del valore (max 100 caratteri).</param>
    /// <returns>Il valore creato.</returns>
    /// <exception cref="DomainException">Se il codice è duplicato o non valido.</exception>
    public OptionValue AddValue(string code, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedCode = code.Trim().ToUpperInvariant();
        var trimmedName = name.Trim();

        if (trimmedCode.Length > 20)
            throw new DomainException("Il codice del valore non può superare 20 caratteri.");

        if (trimmedName.Length > 100)
            throw new DomainException("Il nome del valore non può superare 100 caratteri.");

        if (_values.Any(v => v.Code == trimmedCode))
            throw new DomainException($"Il valore con codice '{trimmedCode}' esiste già in questo gruppo.");

        var value = new OptionValue(this, trimmedCode, trimmedName, _values.Count);
        _values.Add(value);
        return value;
    }

    /// <summary>
    /// Rimuove un valore dal gruppo.
    /// </summary>
    /// <param name="valueId">Identificatore del valore da rimuovere.</param>
    /// <exception cref="DomainException">Se il valore non esiste.</exception>
    public void RemoveValue(int valueId)
    {
        var value = _values.FirstOrDefault(v => v.Id == valueId)
            ?? throw new DomainException("Valore non trovato.");

        _values.Remove(value);
    }

    /// <summary>
    /// Attiva il gruppo di opzioni nel catalogo.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il gruppo di opzioni nel catalogo.
    /// </summary>
    public void Deactivate() => IsActive = false;
}
