using System.ComponentModel;
using Microsoft.Extensions.AI;

namespace ErpSerramenti.Application.Assistant;

/// <summary>
/// Fornitore di strumenti per la navigazione dell'applicazione.
/// </summary>
public sealed class NavigationTools(IAssistantNavigator navigator) : IAssistantToolProvider
{
    /// <summary>
    /// Restituisce gli strumenti disponibili per questa area.
    /// </summary>
    /// <returns>Collezione di strumenti AIFunction.</returns>
    public IEnumerable<AssistantTool> GetTools()
    {
        yield return new AssistantTool(
            AIFunctionFactory.Create(
                OpenScreenAsync,
                "open_screen",
                "Apre una schermata del programma quando l'utente vuole vedere o lavorare a mano su un elenco."),
            AssistantToolKind.Read,
            AssistantAreas.Navigation);
    }

    private Task<string> OpenScreenAsync(
        [Description("Chiave della schermata: parties (anagrafiche clienti e fornitori), profiles (profili e sistemi), materials (articoli, vetri, finiture e costi), catalog (tipologie, aperture, accessori), pricelists (listini), documents (preventivi e ordini), production (produzione), settings (utenti), ai (impostazioni dell'assistente)")]
        string screen,
        CancellationToken ct = default)
    {
        var key = screen.Trim().ToLowerInvariant();
        var result = navigator.Open(key)
            ? "Schermata aperta."
            : "Schermata sconosciuta: " + screen;
        return Task.FromResult(result);
    }
}
