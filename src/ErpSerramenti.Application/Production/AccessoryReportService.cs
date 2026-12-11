using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Production;

/// <summary>Servizio per la costruzione della distinta accessori a partire da un ordine di vendita.</summary>
public sealed class AccessoryReportService
{
    private readonly ISalesDocumentRepository _documents;
    private readonly IPartyRepository _parties;
    private readonly ICompanyProfileReader _company;
    private readonly IAccessoryRepository _accessories;
    private readonly IOpeningTypeRepository _openingTypes;

    /// <summary>Inizializza una nuova istanza di <see cref="AccessoryReportService"/>.</summary>
    public AccessoryReportService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        IAccessoryRepository accessories,
        IOpeningTypeRepository openingTypes)
    {
        _documents = documents;
        _parties = parties;
        _company = company;
        _accessories = accessories;
        _openingTypes = openingTypes;
    }

    /// <summary>Costruisce la distinta accessori per il documento specificato.</summary>
    /// <param name="documentId">Identificativo del documento di vendita.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il <see cref="AccessoryReport"/> completo.</returns>
    public async Task<AccessoryReport> BuildAsync(int documentId, CancellationToken ct)
    {
        var document = await _documents.GetAsync(documentId, ct)
            ?? throw new DomainException("Documento non trovato.");

        if (document.Kind != ErpSerramenti.Domain.Sales.SalesDocumentKind.Order)
            throw new DomainException("Solo gli ordini possono andare in produzione, i preventivi no.");

        var customer = await _parties.GetAsync(document.CustomerId, ct)
            ?? throw new DomainException("Cliente non trovato.");

        var company = await _company.GetAsync(ct);

        var warnings = new List<string>();
        var collected = new List<(int AccessoryId, string Position, decimal WidthMm, decimal HeightMm, decimal? DepthMm, int Pieces, decimal Quantity)>();
        var openingTypeCache = new Dictionary<int, OpeningType?>();
        var accessoryCache = new Dictionary<int, Accessory?>();

        foreach (var line in document.Lines)
        {
            if (line.Configuration is null)
                continue;

            if (line.Configuration.AccessoryIds.Count == 0)
                continue;

            try
            {
                var openingType = openingTypeCache.TryGetValue(line.Configuration.OpeningTypeId, out var cachedOt)
                    ? cachedOt
                    : openingTypeCache[line.Configuration.OpeningTypeId] = await _openingTypes.GetAsync(line.Configuration.OpeningTypeId, ct);

                var sashCount = openingType?.Layout.CountSashes() ?? 0;

                foreach (var accessoryId in line.Configuration.AccessoryIds)
                {
                    var accessory = accessoryCache.TryGetValue(accessoryId, out var cachedAcc)
                        ? cachedAcc
                        : accessoryCache[accessoryId] = await _accessories.GetAsync(accessoryId, ct);

                    if (accessory is null)
                    {
                        warnings.Add($"Posizione {line.Sequence}: accessorio {accessoryId} non trovato.");
                        continue;
                    }

                    var size = accessory.SizeFor(line.Configuration.WidthMm, line.Configuration.HeightMm);
                    var quantity = accessory.QuantityFor(line.Configuration.WidthMm, line.Configuration.HeightMm, sashCount) * line.Quantity;

                    collected.Add((
                        accessoryId,
                        $"Pos. {line.Sequence}",
                        size.WidthMm,
                        size.HeightMm,
                        size.DepthMm,
                        line.Quantity,
                        quantity));
                }
            }
            catch (DomainException ex)
            {
                warnings.Add($"Posizione {line.Sequence}: {ex.Message}");
            }
        }

        if (collected.Count == 0)
            throw new DomainException("L'ordine non ha accessori: aggiungili nelle posizioni.");

        var groups = new List<AccessoryGroup>();

        foreach (var group in collected
                     .GroupBy(c => c.AccessoryId)
                     .OrderBy(g => g.Key))
        {
            var accessoryId = group.Key;
            var accessory = accessoryCache.TryGetValue(accessoryId, out var acc) ? acc : null;

            if (accessory is null)
                continue;

            var merged = group
                .GroupBy(c => (c.Position, c.WidthMm, c.HeightMm, c.DepthMm))
                .Select(g => new AccessoryListRow(
                    g.Key.Position,
                    g.Key.WidthMm,
                    g.Key.HeightMm,
                    g.Key.DepthMm,
                    g.Sum(x => x.Pieces),
                    g.Sum(x => x.Quantity)))
                .OrderByDescending(r => r.HeightMm)
                .ThenByDescending(r => r.WidthMm)
                .ThenBy(r => r.Position)
                .ToList();

            groups.Add(new AccessoryGroup(
                accessoryId,
                accessory.Code,
                accessory.Name,
                CategoryLabel(accessory.Category),
                accessory.QuantityUnit,
                merged));
        }

        groups = groups
            .OrderBy(g => g.Category)
            .ThenBy(g => g.Code)
            .ToList();

        return new AccessoryReport(document, customer, company, groups, warnings);
    }

    private static string CategoryLabel(AccessoryCategory category) => category switch
    {
        AccessoryCategory.ShutterBox => "Cassonetto",
        AccessoryCategory.Sill => "Davanzale",
        AccessoryCategory.InsectScreen => "Zanzariera",
        AccessoryCategory.RollerShutter => "Tapparella",
        AccessoryCategory.TrimProfile => "Coprifilo",
        _ => "Altro"
    };
}
