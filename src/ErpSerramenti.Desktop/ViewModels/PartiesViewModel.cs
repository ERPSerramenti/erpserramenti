using System.Collections.ObjectModel;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Parties;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// ViewModel per la gestione delle anagrafiche.
/// </summary>
public partial class PartiesViewModel : ViewModelBase, ILoadablePage
{
    private readonly PartyService service;
    private readonly PaymentTermService paymentTermService;

    /// <summary>
    /// Filtri per ruolo anagrafica disponibili.
    /// </summary>
    public static IReadOnlyList<PartyRoleFilter> RoleFilters { get; } = Enum.GetValues<PartyRoleFilter>();

    /// <summary>
    /// Collezione delle anagrafiche visualizzate.
    /// </summary>
    public ObservableCollection<Party> Items { get; } = [];

    /// <summary>
    /// Collezione delle condizioni di pagamento.
    /// </summary>
    public ObservableCollection<PaymentTerm> PaymentTerms { get; } = [];

    /// <summary>
    /// Anagrafica selezionata nella lista.
    /// </summary>
    [ObservableProperty]
    private Party? selectedItem;

    /// <summary>
    /// Testo di ricerca per nome, codice o P.IVA.
    /// </summary>
    [ObservableProperty]
    private string searchText = string.Empty;

    /// <summary>
    /// Filtro per ruolo anagrafica.
    /// </summary>
    [ObservableProperty]
    private PartyRoleFilter roleFilter;

    /// <summary>
    /// Indica se mostrare anche le anagrafiche disattivate.
    /// </summary>
    [ObservableProperty]
    private bool showInactive;

    /// <summary>
    /// Codice dell'anagrafica in modifica.
    /// </summary>
    [ObservableProperty]
    private string code = string.Empty;

    /// <summary>
    /// Ragione sociale dell'anagrafica in modifica.
    /// </summary>
    [ObservableProperty]
    private string name = string.Empty;

    /// <summary>
    /// Indica se l'anagrafica è un cliente.
    /// </summary>
    [ObservableProperty]
    private bool isCustomer = true;

    /// <summary>
    /// Indica se l'anagrafica è un fornitore.
    /// </summary>
    [ObservableProperty]
    private bool isSupplier;

    /// <summary>
    /// Indica se l'anagrafica è un produttore di sistemi.
    /// </summary>
    [ObservableProperty]
    private bool isSystemManufacturer;

    /// <summary>
    /// Partita IVA dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? vatNumber;

    /// <summary>
    /// Codice fiscale dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? taxCode;

    /// <summary>
    /// Codice SDI dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? sdiCode;

    /// <summary>
    /// Indirizzo email dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? email;

    /// <summary>
    /// Indirizzo PEC dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? pec;

    /// <summary>
    /// Numero di telefono dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? phone;

    /// <summary>
    /// Note dell'anagrafica.
    /// </summary>
    [ObservableProperty]
    private string? notes;

    /// <summary>
    /// Condizione di pagamento selezionata.
    /// </summary>
    [ObservableProperty]
    private PaymentTerm? selectedPaymentTerm;

    /// <summary>
    /// Messaggio di errore da mostrare all'utente.
    /// </summary>
    [ObservableProperty]
    private string? errorMessage;

    /// <summary>
    /// Indica se si sta modificando un'anagrafica esistente.
    /// </summary>
    [ObservableProperty]
    private bool isEditingExisting;

    /// <summary>
    /// Costruttore del ViewModel anagrafiche.
    /// </summary>
    /// <param name="service">Servizio applicativo anagrafiche.</param>
    /// <param name="paymentTermService">Servizio applicativo condizioni di pagamento.</param>
    public PartiesViewModel(PartyService service, PaymentTermService paymentTermService)
    {
        this.service = service;
        this.paymentTermService = paymentTermService;
    }

    /// <summary>
    /// Ricarica le condizioni di pagamento e la lista delle anagrafiche.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        var terms = await paymentTermService.ListAsync(false, CancellationToken.None);
        PaymentTerms.Clear();
        foreach (var term in terms)
        {
            PaymentTerms.Add(term);
        }

        var list = await service.SearchAsync(SearchText, RoleFilter, ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }
    }

    partial void OnSearchTextChanged(string value) => _ = LoadItemsAsync();

    partial void OnRoleFilterChanged(PartyRoleFilter value) => _ = LoadItemsAsync();

    partial void OnShowInactiveChanged(bool value) => _ = LoadItemsAsync();

    partial void OnSelectedItemChanged(Party? value)
    {
        if (value is not null)
        {
            Code = value.Code;
            Name = value.Name;
            IsCustomer = value.IsCustomer;
            IsSupplier = value.IsSupplier;
            IsSystemManufacturer = value.IsSystemManufacturer;
            VatNumber = value.VatNumber;
            TaxCode = value.TaxCode;
            SdiCode = value.SdiCode;
            Email = value.Email;
            Pec = value.Pec;
            Phone = value.Phone;
            Notes = value.Notes;
            SelectedPaymentTerm = PaymentTerms.FirstOrDefault(p => p.Id == value.PaymentTermId);
            IsEditingExisting = true;
        }
    }

    /// <summary>
    /// Prepara la creazione di una nuova anagrafica.
    /// </summary>
    [RelayCommand]
    private void New()
    {
        Code = string.Empty;
        Name = string.Empty;
        IsCustomer = true;
        IsSupplier = false;
        IsSystemManufacturer = false;
        VatNumber = null;
        TaxCode = null;
        SdiCode = null;
        Email = null;
        Pec = null;
        Phone = null;
        Notes = null;
        SelectedPaymentTerm = null;
        SelectedItem = null;
        IsEditingExisting = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Salva l'anagrafica (creazione o aggiornamento).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var input = new PartyInput(
                Code,
                Name,
                IsCustomer,
                IsSupplier,
                IsSystemManufacturer,
                VatNumber,
                TaxCode,
                SdiCode,
                Email,
                Pec,
                Phone,
                SelectedPaymentTerm?.Id,
                Notes);

            if (IsEditingExisting && SelectedItem is not null)
            {
                await service.UpdateAsync(SelectedItem.Id, input, CancellationToken.None);
            }
            else
            {
                await service.CreateAsync(input, CancellationToken.None);
            }

            await LoadAsync();
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (DbUpdateConcurrencyException)
        {
            ErrorMessage = "Il record è stato modificato da un'altra postazione. Ricarica e riprova.";
        }
    }

    /// <summary>
    /// Attiva o disattiva l'anagrafica selezionata.
    /// </summary>
    [RelayCommand]
    private async Task ToggleActiveAsync()
    {
        if (SelectedItem is null)
        {
            return;
        }

        await service.SetActiveAsync(SelectedItem.Id, !SelectedItem.IsActive, CancellationToken.None);
        await LoadAsync();
    }

    private async Task LoadItemsAsync()
    {
        var list = await service.SearchAsync(SearchText, RoleFilter, ShowInactive, CancellationToken.None);
        Items.Clear();
        foreach (var item in list)
        {
            Items.Add(item);
        }
    }
}
