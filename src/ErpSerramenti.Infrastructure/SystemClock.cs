using ErpSerramenti.Application.Abstractions;

namespace ErpSerramenti.Infrastructure;

/// <summary>
/// Implementazione di <see cref="IClock"/> basata sull'orologio di sistema UTC.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <summary>
    /// Restituisce la data e ora corrente in UTC.
    /// </summary>
    public DateTimeOffset Now => DateTimeOffset.UtcNow;
}
