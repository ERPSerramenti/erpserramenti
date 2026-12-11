using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Cutting;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Production;

/// <summary>Servizio per la costruzione del report di taglio a partire da un documento di vendita.</summary>
public sealed class CuttingReportService
{
    private readonly ISalesDocumentRepository _documents;
    private readonly IPartyRepository _parties;
    private readonly ICompanyProfileReader _company;
    private readonly IProfileRepository _profiles;
    private readonly PositionCalculationService _calculation;

    /// <summary>Inizializza una nuova istanza di <see cref="CuttingReportService"/>.</summary>
    public CuttingReportService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        IProfileRepository profiles,
        PositionCalculationService calculation)
    {
        _documents = documents;
        _parties = parties;
        _company = company;
        _profiles = profiles;
        _calculation = calculation;
    }

    /// <summary>Costruisce il report di taglio per il documento specificato.</summary>
    /// <param name="documentId">Identificativo del documento di vendita.</param>
    /// <param name="settings">Impostazioni di taglio (kerf, scarto testa, minimo ritaglio).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il <see cref="CuttingReport"/> completo.</returns>
    public async Task<CuttingReport> BuildAsync(
        int documentId,
        CuttingSettings settings,
        CancellationToken ct)
    {
        var document = await _documents.GetAsync(documentId, ct)
            ?? throw new DomainException("Documento non trovato.");

        // In produzione vanno solo gli ordini, mai i preventivi.
        if (document.Kind != ErpSerramenti.Domain.Sales.SalesDocumentKind.Order)
            throw new DomainException("Solo gli ordini possono andare in produzione, i preventivi no.");

        var customer = await _parties.GetAsync(document.CustomerId, ct)
            ?? throw new DomainException("Cliente non trovato.");

        var company = await _company.GetAsync(ct);

        var warnings = new List<string>();
        var collected = new List<(ProfileCut Cut, string Position, int Quantity)>();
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

                foreach (var cut in calc.Bom.Cuts)
                    collected.Add((cut, $"Pos. {line.Sequence}", cut.Quantity * line.Quantity));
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
            warnings.Add("Il documento non ha posizioni di serramento da tagliare.");

        var groups = new List<CuttingProfileGroup>();

        foreach (var group in collected
                     .GroupBy(c => c.Cut.ProfileId)
                     .OrderBy(g => g.First().Cut.Code))
        {
            var profileId = group.Key;
            var profile = await _profiles.GetAsync(profileId, ct);
            var barLength = profile is { BarLengthMm: > 0 } ? profile.BarLengthMm : 6000m;

            var rows = group
                .Select(c => new CutListRow(
                    c.Position,
                    GetRoleLabel(c.Cut.Role) + (c.Cut.BendRadiusMm is decimal br ? $" curvato R {br:0}" : ""),
                    c.Cut.CutLengthMm,
                    c.Cut.AngleStart,
                    c.Cut.AngleEnd,
                    c.Quantity))
                .OrderByDescending(r => r.LengthMm)
                .ThenBy(r => r.Position)
                .ToList();

            var pieces = rows
                .SelectMany(r => Enumerable.Range(0, r.Quantity)
                    .Select(_ => new CutPiece(
                        $"{r.Position} {r.Role}",
                        r.LengthMm,
                        r.AngleStart,
                        r.AngleEnd)))
                .ToList();

            var plan = BarOptimizer.Optimize(pieces, barLength, settings);

            if (plan.Unplaceable.Count > 0)
                warnings.Add(
                    $"{group.First().Cut.Code}: {plan.Unplaceable.Count} pezzi più lunghi della barra da {barLength} mm.");

            groups.Add(new CuttingProfileGroup(
                profileId,
                group.First().Cut.Code,
                profile?.Description ?? "",
                barLength,
                plan,
                rows));
        }

        return new CuttingReport(document, customer, company, settings, groups, warnings);
    }

    internal static string GetRoleLabel(ProfileRole role) => role switch
    {
        ProfileRole.Frame => "Telaio",
        ProfileRole.Sash => "Anta",
        ProfileRole.Mullion => "Piantone",
        ProfileRole.Transom => "Traverso",
        ProfileRole.GlazingBead => "Fermavetro",
        _ => role.ToString()
    };
}
