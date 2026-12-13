using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>Riga della griglia delle maggiorazioni con etichette pronte per la visualizzazione.</summary>
/// <param name="Surcharge">La maggiorazione sottostante.</param>
/// <param name="KindLabel">Etichetta italiana del tipo di maggiorazione.</param>
/// <param name="ItemLabel">Etichetta dell'elemento a cui si applica.</param>
/// <param name="ModeLabel">Etichetta italiana della modalità di calcolo.</param>
/// <param name="AmountText">Importo formattato con unità di misura.</param>
public sealed record SurchargeRow(
    Surcharge Surcharge,
    string KindLabel,
    string ItemLabel,
    string ModeLabel,
    string AmountText);
