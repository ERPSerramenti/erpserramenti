namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Rappresenta un'azione in attesa di conferma da parte dell'utente.
/// </summary>
/// <param name="ToolName">Nome della funzione da eseguire.</param>
/// <param name="Title">Descrizione della funzione mostrata all'utente.</param>
/// <param name="Arguments">Coppie nome-valore degli argomenti formattati per la visualizzazione.</param>
public sealed record PendingAction(string ToolName, string Title, IReadOnlyList<KeyValuePair<string, string>> Arguments);
