using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Parte parziale del ViewModel per la gestione delle immagini dei prodotti.
/// </summary>
public partial class TradeProductsViewModel
{
    /// <summary>Collezione delle immagini del prodotto selezionato.</summary>
    public ObservableCollection<TradeProductImage> Images { get; } = [];

    /// <summary>Immagine mostrata in grande.</summary>
    [ObservableProperty]
    public partial TradeProductImage? PreviewImage { get; set; }

    /// <summary>Indica se è possibile aggiungere immagini (prodotto salvato).</summary>
    public bool CanAddImages => SelectedItem is not null;

    /// <summary>Suggerimento per l'utente sulle immagini.</summary>
    public string ImagesHint => SelectedItem is null
        ? "Salva il prodotto, poi aggiungi le immagini."
        : "Scegli o trascina qui le immagini (JPG, PNG, WebP). La prima è la principale.";

    /// <summary>Carica le immagini del prodotto specificato.</summary>
    private async Task LoadImagesAsync(TradeProduct? product)
    {
        Images.Clear();
        PreviewImage = null;
        OnPropertyChanged(nameof(CanAddImages));
        OnPropertyChanged(nameof(ImagesHint));

        if (product is null)
            return;

        var images = await imageService.ListAsync(product.Id, CancellationToken.None);
        foreach (var img in images)
            Images.Add(img);

        PreviewImage = Images.FirstOrDefault();
    }

    /// <summary>Aggiunge una o più immagini al prodotto selezionato.</summary>
    public async Task AddImagesAsync(IReadOnlyList<(string Name, byte[] Content)> files)
    {
        if (SelectedItem is null)
        {
            ErrorMessage = "Salva il prodotto prima di aggiungere immagini.";
            return;
        }

        bool anySuccess = false;

        foreach (var f in files)
        {
            try
            {
                await imageService.AddAsync(SelectedItem.Id, f.Name, f.Content, CancellationToken.None);
                anySuccess = true;
            }
            catch (DomainException ex)
            {
                ErrorMessage = $"{f.Name}: {ex.Message}";
            }
        }

        await LoadImagesAsync(SelectedItem);

        if (anySuccess)
            StatusMessage = "Immagini aggiunte.";
    }

    /// <summary>Rimuove un'immagine dal prodotto.</summary>
    [RelayCommand]
    private async Task RemoveImageAsync(TradeProductImage? image)
    {
        if (image is null)
            return;

        try
        {
            await imageService.RemoveAsync(image.Id, CancellationToken.None);
            await LoadImagesAsync(SelectedItem);
            StatusMessage = "Immagine tolta.";
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Imposta un'immagine come principale.</summary>
    [RelayCommand]
    private async Task SetMainImageAsync(TradeProductImage? image)
    {
        if (image is null)
            return;

        try
        {
            await imageService.SetMainAsync(image.Id, CancellationToken.None);
            await LoadImagesAsync(SelectedItem);
            StatusMessage = "Immagine principale cambiata.";
            ErrorMessage = null;
        }
        catch (DomainException ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    /// <summary>Mostra un'immagine in anteprima.</summary>
    [RelayCommand]
    private void ShowImage(TradeProductImage? image) => PreviewImage = image;
}
