namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Classifica la natura di uno strumento esposto all'assistente AI.
/// </summary>
public enum AssistantToolKind
{
    /// <summary>
    /// Strumento di sola lettura: può essere eseguito immediatamente senza chiedere il permesso.
    /// </summary>
    Read,

    /// <summary>
    /// Strumento che modifica i dati: richiede la conferma esplicita dell'utente prima dell'esecuzione.
    /// </summary>
    Write,
}
