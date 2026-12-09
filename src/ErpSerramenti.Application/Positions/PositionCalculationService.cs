using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Calc.Hardware;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Positions;

/// <summary>
/// Servizio per il calcolo completo di una posizione (finestra configurata).
/// </summary>
public sealed class PositionCalculationService
{
    private readonly IOpeningTypeRepository _openingTypes;
    private readonly IProfileRepository _profiles;
    private readonly HardwareSheetService _hardwareSheets;
    private readonly CostRuleService _costRules;
    private readonly IFinishRepository _finishes;
    private readonly IAccessoryRepository _accessories;
    private readonly IArticleRepository _articles;

    /// <summary>
    /// Costruttore del servizio.
    /// </summary>
    public PositionCalculationService(
        IOpeningTypeRepository openingTypes,
        IProfileRepository profiles,
        HardwareSheetService hardwareSheets,
        CostRuleService costRules,
        IFinishRepository finishes,
        IAccessoryRepository accessories,
        IArticleRepository articles)
    {
        _openingTypes = openingTypes;
        _profiles = profiles;
        _hardwareSheets = hardwareSheets;
        _costRules = costRules;
        _finishes = finishes;
        _accessories = accessories;
        _articles = articles;
    }

    /// <summary>
    /// Calcola una posizione completa: distinta base, ferramenta, costi e avvisi.
    /// </summary>
    /// <param name="request">I dati della posizione da calcolare.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il risultato del calcolo.</returns>
    public async Task<PositionCalculation> CalculateAsync(PositionRequest request, CancellationToken ct)
    {
        var warnings = new List<string>();

        // a) Load opening type and validate dimensions
        var openingType = await _openingTypes.GetAsync(request.OpeningTypeId, ct)
            ?? throw new DomainException("Tipologia non trovata.");

        if (!openingType.AcceptsSize(request.WidthMm, request.HeightMm))
        {
            throw new DomainException(
                $"Misure fuori dai limiti della tipologia ({openingType.MinWidthMm}-{openingType.MaxWidthMm} × {openingType.MinHeightMm}-{openingType.MaxHeightMm} mm).");
        }

        // b) Load profiles and build ProfileSpecs
        var frameSpec = await LoadProfileSpecAsync(request.FrameProfileId, ct, warnings);
        ProfileSpec? sashSpec = null;
        ProfileSpec? beadSpec = null;
        ProfileSpec? mullionSpec = null;

        if (request.SashProfileId.HasValue)
            sashSpec = await LoadProfileSpecAsync(request.SashProfileId.Value, ct, warnings);

        if (request.GlazingBeadProfileId.HasValue)
            beadSpec = await LoadProfileSpecAsync(request.GlazingBeadProfileId.Value, ct, warnings);

        if (request.MullionProfileId.HasValue)
            mullionSpec = await LoadProfileSpecAsync(request.MullionProfileId.Value, ct, warnings);

        // c) Calculate BOM
        var spec = new WindowSpec(
            request.WidthMm,
            request.HeightMm,
            openingType.SashCount,
            frameSpec,
            sashSpec,
            beadSpec,
            mullionSpec,
            request.SashMeetingOverlapMm);

        var bom = new WindowBomCalculator().Calculate(spec);

        // d) Hardware resolution
        var hardware = new List<HardwareLine>();

        // La ferramenta arriva dagli articoli della scheda importata dal fornitore:
        // ogni riga è un pezzo con il suo costo.
        var hardwareSheet = await _hardwareSheets.FindForAsync(request.OpeningTypeId, request.SystemId, request.HardwareSheetId, ct);
        IReadOnlyList<HardwareSheetItem> hardwareItems = hardwareSheet?.ItemsFor(request.OpeningTypeId) ?? [];

        if (openingType.SashCount > 0)
        {
            if (hardwareSheet is null)
                warnings.Add($"Ferramenta non calcolata: nessuna scheda ferramenta contiene la tipologia {openingType.Name}. Importa il file del fornitore in Catalogo tecnico > Schede ferramenta. Il preventivo si può fare lo stesso, senza il costo della ferramenta.");
            else if (hardwareItems.Count == 0)
                warnings.Add($"La scheda ferramenta {hardwareSheet.Code} non contiene articoli per la tipologia {openingType.Name}.");
        }

        // e) Cost calculation
        var costLookup = new Dictionary<string, UnitCost>();

        // Profile costs from BOM cuts
        foreach (var cut in bom.Cuts)
        {
            var key = $"Profilo:{cut.ProfileId}";
            var rule = await _costRules.GetCurrentAsync(CostItemKind.Profile, cut.ProfileId, request.Date, ct);
            if (rule is not null)
                costLookup[key] = new UnitCost(rule.Unit, rule.Amount, rule.MinimumQuantity);
            else
            {
                warnings.Add($"Costo mancante: Profilo {cut.ProfileId}.");
                costLookup[key] = new UnitCost(CostUnit.PerMeter, 0, 0);
            }
        }

        // Glass cost
        var glassKey = $"Vetro:{request.GlassId}";
        var glassRule = await _costRules.GetCurrentAsync(CostItemKind.Glass, request.GlassId, request.Date, ct);
        if (glassRule is not null)
            costLookup[glassKey] = new UnitCost(glassRule.Unit, glassRule.Amount, glassRule.MinimumQuantity);
        else
        {
            warnings.Add($"Costo mancante: Vetro {request.GlassId}.");
            costLookup[glassKey] = new UnitCost(CostUnit.PerSquareMeter, 0, 0);
        }

        // Accessory costs
        var accessoryLines = new List<HardwareLine>();
        foreach (var accId in request.AccessoryIds)
        {
            var accessory = await _accessories.GetAsync(accId, ct);
            if (accessory is null) continue;

            if (accessory.ArticleId.HasValue)
            {
                var accKey = $"Ferramenta:{accessory.ArticleId.Value}";
                if (!costLookup.ContainsKey(accKey))
                {
                    var accRule = await _costRules.GetCurrentAsync(CostItemKind.Article, accessory.ArticleId.Value, request.Date, ct);
                    if (accRule is not null)
                        costLookup[accKey] = new UnitCost(accRule.Unit, accRule.Amount, accRule.MinimumQuantity);
                    else
                    {
                        warnings.Add($"Costo mancante: Articolo {accessory.ArticleId.Value}.");
                        costLookup[accKey] = new UnitCost(CostUnit.PerPiece, 0, 0);
                    }
                }

                var qty = accessory.QuantityFor(request.WidthMm, request.HeightMm);
                accessoryLines.Add(new HardwareLine(accessory.ArticleId.Value, qty));
            }
        }

        // Build profile weight lookup from BOM cuts
        var profileWeights = new Dictionary<int, decimal>();
        foreach (var cut in bom.Cuts)
        {
            if (!profileWeights.ContainsKey(cut.ProfileId))
            {
                var profile = await _profiles.GetAsync(cut.ProfileId, ct);
                profileWeights[cut.ProfileId] = profile?.WeightKgPerMeter ?? 0m;
            }
        }

        var allHardware = hardware.Concat(accessoryLines).ToList();

        var costLines = new MaterialCostCalculator().Calculate(
            bom,
            allHardware,
            request.GlassId,
            profileWeights,
            (kind, id) => costLookup.TryGetValue($"{kind}:{id}", out var uc) ? uc : null).ToList();

        // Costo della ferramenta della scheda
        foreach (var item in hardwareItems)
        {
            var label = string.IsNullOrWhiteSpace(item.Description) ? item.ArticleCode : $"{item.ArticleCode} {item.Description}";
            costLines.Add(new CostLine("Ferramenta", item.Id, label, 1m, CostUnit.PerPiece, item.Cost, item.Cost));
        }

        // f) Finish costs
        if (request.FinishId.HasValue)
        {
            var finish = await _finishes.GetAsync(request.FinishId.Value, ct)
                ?? throw new DomainException("Finitura non trovata.");

            var profileMeters = new Dictionary<int, decimal>();
            foreach (var cut in bom.Cuts)
            {
                if (!profileMeters.ContainsKey(cut.ProfileId))
                    profileMeters[cut.ProfileId] = 0m;
                profileMeters[cut.ProfileId] += cut.CutLengthMm * cut.Quantity / 1000m;
            }

            foreach (var (profileId, meters) in profileMeters)
            {
                var profile = await _profiles.GetAsync(profileId, ct);
                var profileCode = profile?.Code ?? profileId.ToString();
                var weightPerMeter = profileWeights.GetValueOrDefault(profileId, 0m);
                var finishCost = finish.CalculateCost(meters, weightPerMeter);

                costLines.Add(new CostLine(
                    "Finitura",
                    finish.Id,
                    $"{finish.Code} su {profileCode}",
                    meters,
                    finish.CostUnit,
                    finish.CostAmount,
                    finishCost));
            }
        }

        // g) Total material cost
        var materialCost = MaterialCostCalculator.Sum(costLines);

        return new PositionCalculation(bom, hardware, costLines, materialCost, warnings);
    }

    private async Task<ProfileSpec> LoadProfileSpecAsync(int profileId, CancellationToken ct, List<string> warnings)
    {
        var profile = await _profiles.GetAsync(profileId, ct)
            ?? throw new DomainException($"Profilo non trovato: {profileId}.");


        return new ProfileSpec(
            profile.Id,
            profile.Code,
            profile.Dimensions,
            profile.WeightKgPerMeter,
            profile.WeldAllowanceMm);
    }
}
