using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Production;

/// <summary>Servizio per la costruzione del report di arcatura a partire da un ordine di vendita.</summary>
public sealed class ArcReportService
{
    private readonly ISalesDocumentRepository _documents;
    private readonly IPartyRepository _parties;
    private readonly ICompanyProfileReader _company;
    private readonly IProfileRepository _profiles;
    private readonly IProfileSystemRepository _systems;
    private readonly PositionCalculationService _calculation;

    /// <summary>Inizializza una nuova istanza di <see cref="ArcReportService"/>.</summary>
    public ArcReportService(
        ISalesDocumentRepository documents,
        IPartyRepository parties,
        ICompanyProfileReader company,
        IProfileRepository profiles,
        IProfileSystemRepository systems,
        PositionCalculationService calculation)
    {
        _documents = documents;
        _parties = parties;
        _company = company;
        _profiles = profiles;
        _systems = systems;
        _calculation = calculation;
    }

    /// <summary>Costruisce il report di arcatura per il documento specificato.</summary>
    /// <param name="documentId">Identificativo del documento di vendita.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il <see cref="ArcReport"/> completo.</returns>
    public async Task<ArcReport> BuildAsync(int documentId, CancellationToken ct)
    {
        var document = await _documents.GetAsync(documentId, ct)
            ?? throw new DomainException("Documento non trovato.");

        if (document.Kind != ErpSerramenti.Domain.Sales.SalesDocumentKind.Order)
            throw new DomainException("Solo gli ordini possono andare in produzione, i preventivi no.");

        var customer = await _parties.GetAsync(document.CustomerId, ct)
            ?? throw new DomainException("Cliente non trovato.");

        var company = await _company.GetAsync(ct);

        var warnings = new List<string>();
        var rows = new List<ArcReportRow>();
        var profileCache = new Dictionary<int, Profile?>();
        var systemCache = new Dictionary<int, ProfileSystem?>();

        foreach (var line in document.Lines)
        {
            if (line.Configuration is null)
                continue;

            IReadOnlyList<ProfileCut> cuts;
            try
            {
                var request = line.Configuration.ToRequest(document.Date);
                cuts = (await _calculation.CalculateAsync(request, ct)).Bom.Cuts;
            }
            catch (DomainException ex)
            {
                warnings.Add($"Posizione {line.Sequence}: {ex.Message}");
                continue;
            }

            foreach (var cut in cuts)
            {
                if (cut.BendRadiusMm is null)
                    continue;

                var profile = profileCache.TryGetValue(cut.ProfileId, out var cachedProfile)
                    ? cachedProfile
                    : profileCache[cut.ProfileId] = await _profiles.GetAsync(cut.ProfileId, ct);

                if (profile is null)
                {
                    warnings.Add($"Posizione {line.Sequence}, {cut.Code}: profilo non trovato.");
                    continue;
                }

                var system = systemCache.TryGetValue(profile.SystemId, out var cachedSys)
                    ? cachedSys
                    : systemCache[profile.SystemId] = await _systems.GetAsync(profile.SystemId, ct);

                var material = system?.Material ?? ProfileMaterial.Pvc;

                ArcPiece arc;
                try
                {
                    arc = ArcBending.Describe(cut.BendRadiusMm.Value, cut.NetLengthMm, profile.Dimensions.FaceWidth);
                }
                catch (ArgumentException ex)
                {
                    warnings.Add($"Posizione {line.Sequence}, {cut.Code}: {ex.Message}");
                    continue;
                }

                var isWood = material is ProfileMaterial.Wood or ProfileMaterial.WoodAluminium;
                var wood = isWood ? ArcBending.Segments(arc) : null;
                var quantity = cut.Quantity * line.Quantity;
                var position = $"Pos. {line.Sequence}";
                var role = CuttingReportService.GetRoleLabel(cut.Role);

                rows.Add(new ArcReportRow(
                    position,
                    cut.Code,
                    profile.Description,
                    role,
                    quantity,
                    material,
                    profile.Dimensions.FaceWidth,
                    arc,
                    wood));
            }
        }

        // Pezzi uguali della stessa posizione (es. le due ante simmetriche) in una riga sola,
        // nell'ordine delle posizioni dell'ordine
        var sortedRows = rows
            .GroupBy(r => (r.Position, r.Code, r.Role, r.Arc.OuterRadiusMm, r.Arc.OuterLengthMm))
            .Select(g => g.First() with { Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (sortedRows.Count == 0)
            throw new DomainException("L'ordine non ha finestre ad arco.");

        return new ArcReport(document, customer, company, sortedRows, warnings);
    }
}
