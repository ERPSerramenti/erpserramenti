namespace ErpSerramenti.Mcp;

/// <summary>
/// Holder per l'istanza di <see cref="IServiceProvider"/> creata dall'host.
/// Permette di accedere ai servizi di dipendenza dopo la costruzione del host,
/// anche durante la configurazione iniziale dei tool MCP.
/// </summary>
internal sealed class ServiceProviderHolder
{
    /// <summary>
    /// Ottiene o imposta il provider di servizi correnti.
    /// </summary>
    public IServiceProvider? Provider { get; set; }

    /// <summary>
    /// Restituisce il provider di servizi corrente.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Lanciata se il provider non è ancora stato impostato (il server non è pronto).
    /// </exception>
    /// <returns>Il provider di servizi registrato.</returns>
    public IServiceProvider Get() =>
        Provider ?? throw new InvalidOperationException("Il server non è ancora pronto.");
}
