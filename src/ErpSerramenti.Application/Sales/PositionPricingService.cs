using ErpSerramenti.Domain.Technical;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Sales;

namespace ErpSerramenti.Application.Sales;

/// <summary>
/// Servizio per il calcolo del prezzo di una posizione.
/// </summary>
public sealed class PositionPricingService
{
    private readonly IPriceListRepository priceListRepository;
    private readonly IFinishRepository finishRepository;
    private readonly IAccessoryRepository accessoryRepository;
    private readonly IGlassRepository glassRepository;

    /// <summary>
    /// Costruttore del servizio di pricing.
    /// </summary>
    /// <param name="priceListRepository">Repository dei listini.</param>
    /// <param name="finishRepository">Repository delle finiture.</param>
    /// <param name="accessoryRepository">Repository degli accessori.</param>
    public PositionPricingService(
        IPriceListRepository priceListRepository,
        IFinishRepository finishRepository,
        IAccessoryRepository accessoryRepository,
        IGlassRepository glassRepository)
    {
        this.glassRepository = glassRepository;
        this.priceListRepository = priceListRepository;
        this.finishRepository = finishRepository;
        this.accessoryRepository = accessoryRepository;
    }

    /// <summary>
    /// Calcola il prezzo di una posizione in base al listino, alla tabella, alla finitura, agli accessori e alle opzioni.
    /// </summary>
    /// <param name="priceListId">Identificativo del listino.</param>
    /// <param name="openingTypeId">Identificativo della tipologia di apertura.</param>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="widthMm">Larghezza in millimetri.</param>
    /// <param name="heightMm">Altezza in millimetri.</param>
    /// <param name="finishId">Identificativo della finitura (opzionale).</param>
    /// <param name="accessoryIds">Identificativi degli accessori.</param>
    /// <param name="optionValueIds">Identificativi dei valori opzione.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il prezzo calcolato della posizione.</returns>
    /// <exception cref="DomainException">Se il listino non esiste, non è attivo, la tabella non è trovata o la misura è fuori scala.</exception>
    public async Task<PositionPrice> PriceAsync(
        int priceListId,
        int openingTypeId,
        int systemId,
        int widthMm,
        int heightMm,
        int? finishId,
        IReadOnlyList<int> accessoryIds,
        IReadOnlyList<int> optionValueIds,
        WindowShape shape,
        CancellationToken ct,
        int? glassId = null)
    {
        var priceList = await priceListRepository.GetAsync(priceListId, ct)
            ?? throw new DomainException("Listino non trovato.");

        if (!priceList.IsActive)
        {
            throw new DomainException("Il listino non è attivo.");
        }

        var table = priceList.FindTable(openingTypeId, systemId)
            ?? throw new DomainException("Nessuna tabella prezzi per questa tipologia nel listino.");

        var basePrice = table.BasePriceFor(widthMm, heightMm)
            ?? throw new DomainException("Misura fuori dalla tabella prezzi.");

        var lines = new List<PositionPriceLine>();

        if (finishId.HasValue)
        {
            var surcharge = priceList.FindSurcharge(SurchargeKind.Finish, finishId.Value);
            if (surcharge is not null)
            {
                var finish = await finishRepository.GetAsync(finishId.Value, ct);
                var description = finish is not null
                    ? "Colore " + finish.Code
                    : "Colore " + finishId.Value;
                lines.Add(new PositionPriceLine(description, surcharge.AmountFor(basePrice, widthMm, heightMm)));
            }
        }

        if (glassId.HasValue)
        {
            var surcharge = priceList.FindSurcharge(SurchargeKind.Glass, glassId.Value);
            if (surcharge is not null)
            {
                var glass = await glassRepository.GetAsync(glassId.Value, ct);
                var description = glass is not null ? "Vetro " + glass.Code : "Vetro " + glassId.Value;
                lines.Add(new PositionPriceLine(description, surcharge.AmountFor(basePrice, widthMm, heightMm)));
            }
        }

        foreach (var accessoryId in accessoryIds)
        {
            var surcharge = priceList.FindSurcharge(SurchargeKind.Accessory, accessoryId);
            if (surcharge is not null)
            {
                var accessory = await accessoryRepository.GetAsync(accessoryId, ct);
                var description = accessory is not null
                    ? "Accessorio " + accessory.Name
                    : "Accessorio " + accessoryId;
                lines.Add(new PositionPriceLine(description, surcharge.AmountFor(basePrice, widthMm, heightMm)));
            }
        }

        foreach (var optionValueId in optionValueIds)
        {
            var surcharge = priceList.FindSurcharge(SurchargeKind.OptionValue, optionValueId);
            if (surcharge is not null)
            {
                var description = "Opzione " + optionValueId;
                lines.Add(new PositionPriceLine(description, surcharge.AmountFor(basePrice, widthMm, heightMm)));
            }
        }

        // Sovrapprezzo per la forma della finestra (inclinata o ad arco)
        if (shape != WindowShape.Rectangle)
        {
            var surcharge = priceList.FindSurcharge(SurchargeKind.Shape, (int)shape);
            if (surcharge is not null)
                lines.Add(new PositionPriceLine(shape switch
                {
                    WindowShape.RoundArch => "Arco a tutto sesto",
                    WindowShape.SegmentalArch => "Arco ribassato",
                    _ => "Forma inclinata"
                }, surcharge.AmountFor(basePrice, widthMm, heightMm)));
        }

        var total = basePrice + lines.Sum(l => l.Amount);

        return new PositionPrice(basePrice, lines, total);
    }
}
