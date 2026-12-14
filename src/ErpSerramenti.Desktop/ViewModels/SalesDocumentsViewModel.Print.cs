using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel per la stampa PDF dei documenti di vendita.
/// </summary>
public partial class SalesDocumentsViewModel
{
    /// <summary>
    /// Se true la stampa mostra l'immagine principale dei prodotti commercializzati (es. porte interne).
    /// </summary>
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    public partial bool PrintImages { get; set; } = true;

    /// <summary>
    /// Renderizza il PDF del documento selezionato.
    /// </summary>
    /// <param name="includeCosts">Se includere i costi nel documento.</param>
    /// <returns>Una tupla con il nome file suggerito e il contenuto, oppure null in caso di errore.</returns>
    public async Task<(string FileName, byte[] Content)?> RenderPdfAsync(bool includeCosts)
    {
        if (SelectedDocument is null) return null;

        try
        {
            var bytes = await printService.RenderAsync(SelectedDocument.Id, includeCosts, PrintImages, CancellationToken.None);
            return (SalesDocumentPrintService.SuggestedFileName(SelectedDocument), bytes);
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
        catch (InvalidOperationException ex)
        {
            ErrorMessage = ex.Message;
            return null;
        }
    }
}
