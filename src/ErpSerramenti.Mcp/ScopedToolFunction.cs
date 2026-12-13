using ErpSerramenti.Application.Assistant;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace ErpSerramenti.Mcp;

/// <summary>
/// Wrapper di <see cref="AIFunction"/> che risolve lo strumento effettivo da un nuovo scope di dipendenza
/// ad ogni chiamata, garantendo che ogni invocazione utilizzi un <c>DbContext</c> fresco.
/// </summary>
/// <param name="metadata">La funzione con i metadati (nome, descrizione, schema JSON).</param>
/// <param name="holder">Il holder del provider di servizi per creare scope.</param>
internal sealed class ScopedToolFunction(AIFunction metadata, ServiceProviderHolder holder)
    : DelegatingAIFunction(metadata)
{
    /// <summary>
    /// Esegue la funzione all'interno di un nuovo scope di dipendenza.
    /// </summary>
    /// <param name="arguments">Gli argomenti della chiamata.</param>
    /// <param name="cancellationToken">Token di annullamento.</param>
    /// <returns>Il risultato dell'invocazione del tool.</returns>
    /// <exception cref="InvalidOperationException">
    /// Lanciata se lo strumento non viene trovato nel registro.
    /// </exception>
    protected override async ValueTask<object?> InvokeCoreAsync(
        AIFunctionArguments arguments,
        CancellationToken cancellationToken)
    {
        await using var scope = holder.Get().CreateAsyncScope();
        var registry = scope.ServiceProvider.GetRequiredService<AssistantToolRegistry>();
        var tool = registry.Find(Name)
            ?? throw new InvalidOperationException(
                $"Lo strumento \"{Name}\" non è stato trovato nel registro.");
        return await tool.Function.InvokeAsync(arguments, cancellationToken);
    }
}
