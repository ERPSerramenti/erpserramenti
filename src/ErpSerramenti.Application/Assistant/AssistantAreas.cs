namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Contiene i nomi delle aree funzionali utilizzate per classificare gli strumenti dell'assistente.
/// </summary>
public static class AssistantAreas
{
    /// <summary>
    /// Area anagrafica clienti.
    /// </summary>
    public const string Customers = "clienti";

    /// <summary>
    /// Area catalogo articoli e materiali.
    /// </summary>
    public const string Catalog = "catalogo";

    /// <summary>
    /// Area vendite e ordini.
    /// </summary>
    public const string Sales = "vendite";

    /// <summary>
    /// Area listini prezzi.
    /// </summary>
    public const string PriceLists = "listini";

    /// <summary>
    /// Area dati tecnici e misurazioni.
    /// </summary>
    public const string Technical = "tecnico";

    /// <summary>
    /// Area profili e configurazioni serramenti.
    /// </summary>
    public const string Profiles = "profili";

    /// <summary>Apertura delle schermate del programma; sempre disponibile e fuori da <see cref="All"/>.</summary>
    public const string Navigation = "navigazione";

    /// <summary>
    /// Ottiene l'elenco completo di tutte le aree funzionali definite.
    /// </summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Customers,
        Catalog,
        Sales,
        PriceLists,
        Technical,
        Profiles,
    ];
}
