namespace ErpSerramenti.Domain.Common;

/// <summary>
/// Eccezione lanciata quando una regola di business del dominio viene violata.
/// </summary>
public class DomainException : Exception
{
    /// <summary>
    /// Inizializza una nuova istanza di <see cref="DomainException"/> con il messaggio specificato.
    /// </summary>
    /// <param name="message">Il messaggio che descrive la violazione.</param>
    public DomainException(string message) : base(message)
    {
    }
}
