using ErpSerramenti.Domain.Common;
namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Set di regole di ferramenta: raccoglie le regole da applicare per un tipo di apertura e un sistema di profili.
/// </summary>
public class HardwareRuleSet : Entity
{
    private readonly List<HardwareRule> _rules = [];

    /// <summary>Codice del set (massimo 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome del set (massimo 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Identificatore del tipo di apertura a cui si applica il set.</summary>
    public int OpeningTypeId { get; private set; }

    /// <summary>Identificatore del sistema di profili; null = tutti i sistemi.</summary>
    public int? SystemId { get; private set; }

    /// <summary>Indica se il set è attivo.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Collezione delle regole del set.</summary>
    public IReadOnlyCollection<HardwareRule> Rules => _rules.AsReadOnly();

    /// <summary>Costruttore privato per EF Core.</summary>
    private HardwareRuleSet() { }

    /// <summary>
    /// Crea un nuovo set di regole di ferramenta.
    /// </summary>
    /// <param name="code">Codice del set.</param>
    /// <param name="name">Nome del set.</param>
    /// <param name="openingTypeId">Identificatore del tipo di apertura.</param>
    /// <param name="systemId">Identificatore del sistema di profili (opzionale).</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public HardwareRuleSet(string code, string name, int openingTypeId, int? systemId)
    {
        Update(code, name, openingTypeId, systemId);
    }

    /// <summary>
    /// Aggiorna i dati del set di regole.
    /// </summary>
    /// <param name="code">Codice del set (massimo 20 caratteri).</param>
    /// <param name="name">Nome del set (massimo 100 caratteri).</param>
    /// <param name="openingTypeId">Identificatore del tipo di apertura.</param>
    /// <param name="systemId">Identificatore del sistema di profili (opzionale).</param>
    /// <exception cref="Domain.Common.DomainException">Se il codice o il nome non sono validi.</exception>
    public void Update(string code, string name, int openingTypeId, int? systemId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new Domain.Common.DomainException("Il codice del set è obbligatorio.");
        code = code.Trim().ToUpperInvariant();
        if (code.Length > 20)
            throw new Domain.Common.DomainException("Il codice del set non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new Domain.Common.DomainException("Il nome del set è obbligatorio.");
        name = name.Trim();
        if (name.Length > 100)
            throw new Domain.Common.DomainException("Il nome del set non può superare 100 caratteri.");
        Code = code;
        Name = name;
        OpeningTypeId = openingTypeId;
        SystemId = systemId;
    }

    /// <summary>
    /// Attiva il set di regole.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva il set di regole.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Aggiunge una regola al set.
    /// </summary>
    /// <param name="articleId">Identificatore dell'articolo (opzionale).</param>
    /// <param name="kitId">Identificatore del kit (opzionale).</param>
    /// <param name="quantity">Quantità (deve essere positiva).</param>
    /// <param name="sashIndex">Indice dell'anta (opzionale, minimo 1).</param>
    /// <param name="side">Fianco di apertura.</param>
    /// <param name="range">Intervallo dimensionale.</param>
    /// <param name="optionValueId">Identificatore del valore opzionale (opzionale).</param>
    /// <returns>La regola creata.</returns>
    /// <exception cref="Domain.Common.DomainException">Se non è indicato un articolo o un kit, o se i parametri non sono validi.</exception>
    public HardwareRule AddRule(
        int? articleId, int? kitId, decimal quantity,
        int? sashIndex, HandSide side, SizeRange range, int? optionValueId)
    {
        if (articleId is null && kitId is null)
            throw new Domain.Common.DomainException("Indicare un articolo oppure un kit.");
        if (quantity <= 0)
            throw new Domain.Common.DomainException("La quantità deve essere maggiore di zero.");
        if (sashIndex.HasValue && sashIndex.Value < 1)
            throw new Domain.Common.DomainException("L'indice dell'anta deve essere almeno 1.");
        range.Validate();

        var sequence = _rules.Count + 1;
        var rule = new HardwareRule(Id, sequence, articleId, kitId, quantity, sashIndex, side, range, optionValueId);
        _rules.Add(rule);
        return rule;
    }

    /// <summary>
    /// Rimuove una regola dal set.
    /// </summary>
    /// <param name="ruleId">Identificatore della regola da rimuovere.</param>
    /// <exception cref="Domain.Common.DomainException">Se la regola non esiste nel set.</exception>
    public void RemoveRule(int ruleId)
    {
        var rule = _rules.FirstOrDefault(r => r.Id == ruleId)
            ?? throw new Domain.Common.DomainException("Regola non trovata nel set.");
        _rules.Remove(rule);
    }

    /// <summary>
    /// Restituisce le regole attive in ordine sequenziale che corrispondono ai criteri specificati.
    /// </summary>
    /// <param name="sashIndex">Indice dell'anta (1-based).</param>
    /// <param name="side">Fianco di apertura.</param>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <param name="selectedOptionValueIds">Identificatori dei valori opzionali selezionati.</param>
    /// <returns>Le regole corrispondenti, ordinate per sequenza.</returns>
    public IEnumerable<HardwareRule> Match(
        int sashIndex, HandSide side, int widthMm, int heightMm,
        IReadOnlyCollection<int> selectedOptionValueIds)
    {
        return _rules
            .Where(r => r.SashIndex is null || r.SashIndex == sashIndex)
            .Where(r => r.Side == HandSide.None || r.Side == side)
            .Where(r => r.Range.Contains(widthMm, heightMm))
            .Where(r => r.OptionValueId is null || selectedOptionValueIds.Contains(r.OptionValueId.Value))
            .OrderBy(r => r.Sequence);
    }
}
