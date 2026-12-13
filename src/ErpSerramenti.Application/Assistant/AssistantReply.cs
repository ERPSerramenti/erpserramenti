namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Rappresenta la risposta dell'assistente AI, con eventuale azione in attesa di conferma.
/// </summary>
/// <param name="Text">Testo della risposta generata dall'AI.</param>
/// <param name="Pending">L'azione in attesa di conferma, oppure <c>null</c> se nessuna conferma è richiesta.</param>
public sealed record AssistantReply(string Text, PendingAction? Pending);
