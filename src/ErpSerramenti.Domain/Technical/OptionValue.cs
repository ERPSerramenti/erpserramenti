using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Valore selezionabile all'interno di un gruppo di opzioni.
/// </summary>
public class OptionValue : Entity
{
    /// <summary>
    /// Chiave esterna del gruppo di opzioni di appartenenza.
    /// </summary>
    public int OptionGroupId { get; private set; }

    /// <summary>
    /// Codice univoco del valore all'interno del gruppo (max 20 caratteri).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Descrizione del valore (max 100 caratteri).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Ordine di visualizzazione del valore nel gruppo.
    /// </summary>
    public int SortOrder { get; private set; }

    /// <summary>
    /// Costruttore per EF Core.
    /// </summary>
    private OptionValue() { }

    /// <summary>
    /// Crea un nuovo valore per il gruppo specificato.
    /// </summary>
    /// <param name="optionGroup">Gruppo di opzioni di appartenenza.</param>
    /// <param name="code">Codice del valore (max 20 caratteri).</param>
    /// <param name="name">Descrizione del valore (max 100 caratteri).</param>
    /// <param name="sortOrder">Ordine di visualizzazione.</param>
    internal OptionValue(OptionGroup optionGroup, string code, string name, int sortOrder)
    {
        OptionGroupId = optionGroup.Id;
        Code = code;
        Name = name;
        SortOrder = sortOrder;
    }
}
