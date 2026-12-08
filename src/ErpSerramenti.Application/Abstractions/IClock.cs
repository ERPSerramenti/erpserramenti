namespace ErpSerramenti.Application.Abstractions;

/// <summary>
/// Fornisce l'orologio di sistema per ottenere la data e ora corrente.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Restituisce la data e ora corrente.
    /// </summary>
    DateTimeOffset Now { get; }
}
