using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Application.Production;

/// <summary>Servizio per la costruzione della distinta vetri a partire da un ordine di vendita.</summary>
public sealed class GlassReportService
{
    private readonly ISalesDocumentRepository _documents;
    private readonly IPartyRepository _parties;
    private readonly ICompanyProfileReader _company;
    private readonly IGlassRepository _glasses;
    private readonly PositionCalculationService _calculation;

    /// <summary>Inizializza una nuova istanza di <see cref="GlassReportService"/>.</summary>
    public GlassReportService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        IGlassRepository glasses,
        PositionCalculationService calculation)
    {
        _documents = documents;
        _parties = parties;
        _company = company;
        _glasses = glasses;
        _calculation = calculation;
    }

    /// <summary>Costruisce la distinta vetri per il documento specificato.</summary>
    /// <param name="documentId">Identificativo del documento di vendita.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il <see cref="GlassReport"/> completo.</returns>
    public async Task<GlassReport> BuildAsync(int documentId, CancellationToken ct)
    {
        var document = await _documents.GetAsync(documentId, ct)
            ?? throw new DomainException("Documento non trovato.");

        if (document.Kind != ErpSerramenti.Domain.Sales.SalesDocumentKind.Order)
            throw new DomainException("Solo gli ordini possono andare in produzione, i preventivi no.");

        var customer = await _parties.GetAsync(document.CustomerId, ct)
            ?? throw new DomainException("Cliente non trovato.");

        var company = await _company.GetAsync(ct);

        var warnings = new List<string>();
        var collected = new List<(int GlassId, string Position, decimal WidthMm, decimal HeightMm, int Quantity, decimal? HeightRightMm, decimal? RadiusMm, decimal? MaxHeightMm)>();
        var hasConfiguration = false;

        foreach (var line in document.Lines)
        {
            if (line.Configuration is null)
                continue;

            hasConfiguration = true;

            try
            {
                var calc = await _calculation.CalculateAsync(
                    line.Configuration.ToRequest(document.Date), ct);

                foreach (var pane in calc.Bom.Glass)
                    collected.Add((
                        line.Configuration.GlassId,
                        $"Pos. {line.Sequence}",
                        pane.WidthMm,
                        pane.HeightMm,
                        pane.Quantity * line.Quantity,
                        pane.HeightRightMm,
                        pane.RadiusMm,
                        pane.MaxHeightMm));
            }
            catch (DomainException ex)
            {
                warnings.Add($"Posizione {line.Sequence}: {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                warnings.Add($"Posizione {line.Sequence}: {ex.Message}");
            }
        }

        if (!hasConfiguration)
            warnings.Add("Il documento non ha posizioni di serramento: non ci sono vetri da ordinare.");

        var groups = new List<GlassGroup>();

        foreach (var group in collected
                     .GroupBy(c => c.GlassId)
                     .OrderBy(g => g.Key))
        {
            var glassId = group.Key;
            var glass = await _glasses.GetAsync(glassId, ct);

            if (glass is null)
                warnings.Add($"Il vetro {glassId} non è più in anagrafica.");

            var merged = group
                .GroupBy(c => (c.Position, c.WidthMm, c.HeightMm, c.HeightRightMm, c.RadiusMm, c.MaxHeightMm))
                .Select(g =>
                {
                    var quantity = g.Sum(x => x.Quantity);
                    var area = Math.Round(
                        g.First().WidthMm * Math.Max(g.First().MaxHeightMm ?? 0m, Math.Max(g.First().HeightMm, g.First().HeightRightMm ?? 0m)) / 1_000_000m * quantity,
                        3,
                        MidpointRounding.AwayFromZero);

                    return new GlassListRow(g.Key.Position, g.Key.WidthMm, g.Key.HeightMm, quantity, area, g.Key.HeightRightMm, g.Key.RadiusMm, g.Key.MaxHeightMm);
                })
                .OrderByDescending(r => r.HeightMm)
                .ThenByDescending(r => r.WidthMm)
                .ThenBy(r => r.Position)
                .ToList();

            groups.Add(new GlassGroup(
                glassId,
                glass?.Code ?? $"Vetro {glassId}",
                glass?.Description ?? "Vetro non trovato in anagrafica",
                glass?.ThicknessMm ?? 0m,
                glass?.Composition,
                merged));
        }

        groups = groups.OrderBy(g => g.Code).ToList();

        return new GlassReport(document, customer, company, groups, warnings);
    }
}
