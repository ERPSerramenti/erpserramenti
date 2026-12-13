using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ErpSerramenti.Desktop.Converters;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel dei listini che gestisce il caricamento,
/// il filtraggio e la selezione degli elementi target per le maggiorazioni.
/// </summary>
public partial class PriceListsViewModel
{
    /// <summary>
    /// Mappa per tipo di maggiorazione: contiene gli elementi selezionabili
    /// (finiture, vetri, accessori, opzioni, forme) già caricati.
    /// </summary>
    private readonly Dictionary<SurchargeKind, List<SurchargeTarget>> targetsByKind = [];

    /// <summary>
    /// Collezione degli elementi target visibili, filtrati in base al tipo di maggiorazione selezionato.
    /// </summary>
    public ObservableCollection<SurchargeTarget> SurchargeTargets { get; } = [];

    /// <summary>
    /// Collezione delle righe della griglia delle maggiorazioni del listino corrente.
    /// </summary>
    public ObservableCollection<SurchargeRow> SurchargeRows { get; } = [];

    /// <summary>
    /// Elemento target selezionato dall'utente per la maggiorazione in modifica.
    /// Quando cambia, aggiorna automaticamente <see cref="SurchargeItemId"/>.
    /// </summary>
    [ObservableProperty]
    public partial SurchargeTarget? SelectedSurchargeTarget { get; set; }

    /// <summary>
    /// Reagisce alla selezione di un target: imposta l'Id dell'elemento corrispondente.
    /// </summary>
    partial void OnSelectedSurchargeTargetChanged(SurchargeTarget? value)
    {
        if (value is not null)
        {
            SurchargeItemId = value.Id;
        }
    }

    /// <summary>
    /// Riga selezionata nella griglia delle maggiorazioni.
    /// Quando cambia, aggiorna il tipo e l'elemento target per consentirne la modifica.
    /// </summary>
    [ObservableProperty]
    public partial SurchargeRow? SelectedSurchargeRow { get; set; }

    /// <summary>
    /// Reagisce alla selezione di una riga: imposta il tipo e l'elemento della maggiorazione,
    /// quindi aggiorna la lista dei target disponibili.
    /// </summary>
    partial void OnSelectedSurchargeRowChanged(SurchargeRow? value)
    {
        if (value is not null)
        {
            SelectedSurchargeKind = value.Surcharge.Kind;
            SurchargeItemId = value.Surcharge.ItemId;
            SelectedSurchargeMode = value.Surcharge.Mode;
            SurchargeAmount = value.Surcharge.Amount;
            RefreshSurchargeTargets();
        }
    }

    /// <summary>
    /// Carica da tutti i servizi gli elementi selezionabili per ciascuna categoria di maggiorazione.
    /// Popola la mappa interna <c>targetsByKind</c> e aggiorna le collezioni visibili.
    /// </summary>
    private async Task LoadSurchargeTargetsAsync()
    {
        var ct = CancellationToken.None;
        targetsByKind.Clear();

        // Finiture
        var finishes = await finishService.ListAsync(false, ct);
        targetsByKind[SurchargeKind.Finish] =
            [.. finishes.Select(f => new SurchargeTarget(f.Id, $"{f.Code} {f.Name}"))];

        // Vetri
        var glasses = await glassService.ListAsync(false, ct);
        targetsByKind[SurchargeKind.Glass] =
            [.. glasses.Select(g => new SurchargeTarget(g.Id, $"{g.Code} {g.Description}"))];

        // Accessori
        var accessories = await accessoryService.ListAsync(false, ct);
        targetsByKind[SurchargeKind.Accessory] =
            [.. accessories.Select(a => new SurchargeTarget(a.Id, $"{a.Code} {a.Name}"))];

        // Opzioni (valori dei gruppi)
        var optionGroups = await optionGroupService.ListAsync(false, ct);
        var optionTargets = new List<SurchargeTarget>();
        foreach (var group in optionGroups)
        {
            foreach (var value in group.Values)
            {
                optionTargets.Add(new SurchargeTarget(value.Id, $"{group.Name}: {value.Name}"));
            }
        }
        targetsByKind[SurchargeKind.OptionValue] = optionTargets;

        // Forme finestra
        targetsByKind[SurchargeKind.Shape] =
        [
            new SurchargeTarget((int)WindowShape.Slanted, EnumDisplayConverter.Label(WindowShape.Slanted)),
            new SurchargeTarget((int)WindowShape.RoundArch, EnumDisplayConverter.Label(WindowShape.RoundArch)),
            new SurchargeTarget((int)WindowShape.SegmentalArch, EnumDisplayConverter.Label(WindowShape.SegmentalArch)),
        ];

        RefreshSurchargeTargets();
        RebuildSurchargeRows();
    }

    /// <summary>
    /// Svuota e riempie <see cref="SurchargeTargets"/> con gli elementi della categoria
    /// attualmente selezionata, quindi ripristina la selezione in base a <see cref="SurchargeItemId"/>.
    /// </summary>
    private void RefreshSurchargeTargets()
    {
        SurchargeTargets.Clear();

        if (targetsByKind.TryGetValue(SelectedSurchargeKind, out var list))
        {
            foreach (var target in list)
            {
                SurchargeTargets.Add(target);
            }
        }

        SelectedSurchargeTarget = SurchargeTargets.FirstOrDefault(t => t.Id == SurchargeItemId);
    }

    /// <summary>
    /// Ricostruisce la griglia delle maggiorazioni (<see cref="SurchargeRows"/>)
    /// a partire dagli elementi correnti in <see cref="SurchargeItems"/>,
    /// risolvendo le etichette degli elementi dalle liste target caricate.
    /// </summary>
    private void RebuildSurchargeRows()
    {
        SurchargeRows.Clear();

        foreach (var s in SurchargeItems)
        {
            var itemLabel = ResolveItemLabel(s.Kind, s.ItemId);
            var modeLabel = EnumDisplayConverter.Label(s.Mode);
            var amountText = s.Mode switch
            {
                SurchargeMode.PercentOfBase => $"{s.Amount:N2} %",
                SurchargeMode.PerSquareMeter => $"{s.Amount:N2} €/m²",
                _ => $"{s.Amount:N2} €",
            };

            SurchargeRows.Add(new SurchargeRow(s, EnumDisplayConverter.Label(s.Kind), itemLabel, modeLabel, amountText));
        }
    }

    /// <summary>
    /// Cerca l'etichetta dell'elemento target per il dato tipo e Id;
    /// se non trovato restituisce un fallback con l'Id numerico.
    /// </summary>
    private string ResolveItemLabel(SurchargeKind kind, int itemId)
    {
        if (targetsByKind.TryGetValue(kind, out var list))
        {
            var target = list.FirstOrDefault(t => t.Id == itemId);
            if (target is not null)
            {
                return target.Label;
            }
        }

        return $"n. {itemId}";
    }
}
