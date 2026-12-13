namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Risultato del test di connessione a un provider AI.
/// </summary>
/// <param name="Success">Indica se il collegamento è riuscito.</param>
/// <param name="Message">Messaggio descrittivo del risultato.</param>
public sealed record AiConnectionTestResult(bool Success, string Message);
