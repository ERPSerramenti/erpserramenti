using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Rappresenta uno strumento disponibile per l'assistente AI, insieme alla sua classificazione.
/// </summary>
/// <param name="Function">La funzione AI che implementa concretamente lo strumento.</param>
/// <param name="Kind">La natura dello strumento (lettura o scrittura).</param>
/// <param name="Area">L'area funzionale di appartenenza dello strumento.</param>
public sealed record AssistantTool(AIFunction Function, AssistantToolKind Kind, string Area)
{
    /// <summary>
    /// Ottiene il nome univoco dello strumento.
    /// </summary>
    public string Name => Function.Name;

    /// <summary>
    /// Indica se lo strumento modifica i dati e richiede quindi la conferma dell'utente.
    /// </summary>
    public bool RequiresConfirmation => Kind == AssistantToolKind.Write;
}
