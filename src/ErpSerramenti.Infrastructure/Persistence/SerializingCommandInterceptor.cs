using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ErpSerramenti.Infrastructure.Persistence;

/// <summary>
/// Intercettore che serializza i comandi sulla stessa connessione.
/// Garantisce che un solo comando sia in esecuzione alla volta,
/// evitando <c>NpgsqlOperationInProgressException</c> quando più
/// operazioni asincrone si sovrappongono sullo stesso <c>DbContext</c>.
/// </summary>
public sealed class SerializingCommandInterceptor : DbCommandInterceptor
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Rilascia il semaforo in modo sicuro: chiama <c>Release</c>
    /// solo se il contatore corrente è zero, evitando
    /// <see cref="SemaphoreFullException"/>.
    /// </summary>
    private void Release()
    {
        if (_gate.CurrentCount == 0)
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione del reader asincrono
    /// per impedire l'avvio di un secondo comando in parallelo.
    /// </summary>
    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione sincrona del reader.
    /// </summary>
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        _gate.Wait();
        return result;
    }

    /// <summary>
    /// Rilascia il semaforo quando il <see cref="System.Data.Common.DbDataReader"/>
    /// viene eliminato, permettendo al prossimo comando di procedere.
    /// </summary>
    public override InterceptionResult DataReaderDisposing(
        DbCommand command,
        DataReaderDisposingEventData eventData,
        InterceptionResult result)
    {
        Release();
        return result;
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione asincrona di una non-query.
    /// </summary>
    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione sincrona di una non-query.
    /// </summary>
    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<int> result)
    {
        _gate.Wait();
        return result;
    }

    /// <summary>
    /// Rilascia il semaforo al termine dell'esecuzione della non-query.
    /// </summary>
    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        Release();
        return new ValueTask<int>(result);
    }

    /// <summary>
    /// Rilascia il semaforo al termine dell'esecuzione sincrona della non-query.
    /// </summary>
    public override int NonQueryExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result)
    {
        Release();
        return result;
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione asincrona di una scalar query.
    /// </summary>
    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Acquisisce il semaforo prima dell'esecuzione sincrona di una scalar query.
    /// </summary>
    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<object> result)
    {
        _gate.Wait();
        return result;
    }

    /// <summary>
    /// Rilascia il semaforo al termine dell'esecuzione asincrona della scalar query.
    /// </summary>
    public override ValueTask<object?> ScalarExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result,
        CancellationToken cancellationToken = default)
    {
        Release();
        return new ValueTask<object?>(result);
    }

    /// <summary>
    /// Rilascia il semaforo al termine dell'esecuzione sincrona della scalar query.
    /// </summary>
    public override object? ScalarExecuted(
        DbCommand command,
        CommandExecutedEventData eventData,
        object? result)
    {
        Release();
        return result;
    }

    /// <summary>
    /// Rilascia il semaforo quando un comando fallisce, per evitare deadlock.
    /// </summary>
    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData)
    {
        Release();
    }

    /// <summary>
    /// Rilascia il semaforo quando un comando asincrono fallisce.
    /// </summary>
    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Release();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Rilascia il semaforo quando un comando viene annullato, per evitare deadlock.
    /// </summary>
    public override void CommandCanceled(DbCommand command, CommandEndEventData eventData)
    {
        Release();
    }

    /// <summary>
    /// Rilascia il semaforo quando un comando asincrono viene annullato.
    /// </summary>
    public override Task CommandCanceledAsync(
        DbCommand command,
        CommandEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Release();
        return Task.CompletedTask;
    }
}
