namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Registro centrale degli strumenti dell'assistente AI: raccoglie gli strumenti di tutti i provider
/// e consente di cercarli per nome o per area funzionale.
/// </summary>
public sealed class AssistantToolRegistry
{
    private readonly Dictionary<string, AssistantTool> _byName;

    /// <summary>
    /// Inizializza il registro materializzando gli strumenti di tutti i provider indicati.
    /// </summary>
    /// <param name="providers">I provider degli strumenti da registrare.</param>
    /// <exception cref="ArgumentNullException"><paramref name="providers"/> è <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">Due strumenti registrati hanno lo stesso nome.</exception>
    public AssistantToolRegistry(IEnumerable<IAssistantToolProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);

        List<AssistantTool> tools = [];
        Dictionary<string, AssistantTool> byName = new(StringComparer.Ordinal);

        foreach (IAssistantToolProvider provider in providers)
        {
            ArgumentNullException.ThrowIfNull(provider);

            foreach (AssistantTool tool in provider.GetTools())
            {
                if (byName.TryGetValue(tool.Name, out AssistantTool? existing))
                {
                    throw new InvalidOperationException(
                        $"Strumento duplicato '{tool.Name}': già fornito per l'area '{existing.Area}', " +
                        $"impossibile registrarlo anche per l'area '{tool.Area}'.");
                }

                byName.Add(tool.Name, tool);
                tools.Add(tool);
            }
        }

        All = tools;
        _byName = byName;
    }

    /// <summary>
    /// Ottiene tutti gli strumenti registrati, nell'ordine di registrazione.
    /// </summary>
    public IReadOnlyList<AssistantTool> All { get; }

    /// <summary>
    /// Seleziona gli strumenti appartenenti alle aree indicate, preservando l'ordine originale di registrazione.
    /// </summary>
    /// <param name="areas">Le aree funzionali da filtrare; se vuota o nulla nessun strumento viene restituito.</param>
    /// <returns>L'elenco degli strumenti corrispondenti.</returns>
    public IReadOnlyList<AssistantTool> ForAreas(IEnumerable<string> areas)
    {
        ArgumentNullException.ThrowIfNull(areas);

        List<string> areaList = [.. areas];
        if (areaList.Count == 0)
        {
            return [];
        }

        List<AssistantTool> result = [];
        foreach (AssistantTool tool in All)
        {
            foreach (string area in areaList)
            {
                if (string.Equals(tool.Area, area, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(tool);
                    break;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Cerca uno strumento per nome esatto (confronto case-sensitive).
    /// </summary>
    /// <param name="name">Il nome dello strumento.</param>
    /// <returns>Lo strumento trovato, oppure <see langword="null"/> se non presente.</returns>
    public AssistantTool? Find(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return _byName.GetValueOrDefault(name);
    }
}
