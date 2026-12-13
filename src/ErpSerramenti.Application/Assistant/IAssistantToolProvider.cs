namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Fornisce all'assistente AI l'insieme degli strumenti relativi a un'area funzionale.
/// </summary>
public interface IAssistantToolProvider
{
    /// <summary>
    /// Restituisce gli strumenti messi a disposizione dal provider.
    /// </summary>
    /// <returns>L'enumerazione degli strumenti.</returns>
    IEnumerable<AssistantTool> GetTools();
}
