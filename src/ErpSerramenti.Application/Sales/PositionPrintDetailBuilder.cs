using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Domain.Catalog;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Technical;
using System.Globalization;

namespace ErpSerramenti.Application.Sales;

/// <summary>Costruisce i dati di stampa per una posizione del preventivo.</summary>
public sealed class PositionPrintDetailBuilder
{
    private static readonly CultureInfo It = new("it-IT");

    private readonly PositionCalculationService _calculation;
    private readonly IOpeningTypeRepository _openingTypeRepo;
    private readonly IOpeningRepository _openingRepo;
    private readonly IAccessoryRepository _accessoryRepo;
    private readonly IProfileRepository _profileRepo;
    private readonly IProfileSystemRepository _profileSystemRepo;
    private readonly IGlassRepository _glassRepo;
    private readonly IFinishRepository _finishRepo;

    /// <summary>Inizializza una nuova istanza di <see cref="PositionPrintDetailBuilder"/>.</summary>
    public PositionPrintDetailBuilder(
        PositionCalculationService calculation,
        IOpeningTypeRepository openingTypeRepo,
        IOpeningRepository openingRepo,
        IAccessoryRepository accessoryRepo,
        IProfileRepository profileRepo,
        IProfileSystemRepository profileSystemRepo,
        IGlassRepository glassRepo,
        IFinishRepository finishRepo)
    {
        _calculation = calculation;
        _openingTypeRepo = openingTypeRepo;
        _openingRepo = openingRepo;
        _accessoryRepo = accessoryRepo;
        _profileRepo = profileRepo;
        _profileSystemRepo = profileSystemRepo;
        _glassRepo = glassRepo;
        _finishRepo = finishRepo;
    }

    /// <summary>Costruisce i dati di stampa per la posizione indicata.</summary>
    /// <param name="line">La riga del documento di vendita.</param>
    /// <param name="date">Data di calcolo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>I dati di stampa, oppure <c>null</c> se la configurazione è assente o il calcolo fallisce.</returns>
    public async Task<PositionPrintDetail?> BuildAsync(
        SalesDocumentLine line,
        DateOnly date,
        CancellationToken ct)
    {
        var c = line.Configuration;
        if (c is null)
            return null;

        PositionCalculation calc;
        try
        {
            calc = await _calculation.CalculateAsync(
                c.ToRequest(date),
                ct);
        }
        catch (DomainException)
        {
            return null;
        }

        var openingType = await _openingTypeRepo.GetAsync(c.OpeningTypeId, ct);
        var system = await _profileSystemRepo.GetAsync(c.SystemId, ct);
        var glass = await _glassRepo.GetAsync(c.GlassId, ct);

        var frameProfile = await _profileRepo.GetAsync(c.FrameProfileId, ct);
        Profile? sashProfile = c.SashProfileId.HasValue
            ? await _profileRepo.GetAsync(c.SashProfileId.Value, ct)
            : null;
        Profile? glazingBeadProfile = c.GlazingBeadProfileId.HasValue
            ? await _profileRepo.GetAsync(c.GlazingBeadProfileId.Value, ct)
            : null;
        Profile? mullionProfile = c.MullionProfileId.HasValue
            ? await _profileRepo.GetAsync(c.MullionProfileId.Value, ct)
            : null;

        Finish? finish = c.FinishId.HasValue
            ? await _finishRepo.GetAsync(c.FinishId.Value, ct)
            : null;

        var details = new List<PrintDetailRow>();

        if (openingType is not null)
            details.Add(new PrintDetailRow("Tipologia", $"{openingType.Code} – {openingType.Name}"));

        details.Add(new PrintDetailRow("Mano", c.Mirrored ? "Sinistra (specchiata)" : "Destra"));
        details.Add(new PrintDetailRow("Misure", c.ArchTotalHeightMm is int ah
            ? $"{c.WidthMm} × {c.HeightMm} mm ai lati, {ah} mm in chiave ({(c.Shape == ErpSerramenti.Domain.Technical.WindowShape.RoundArch ? "arco a tutto sesto" : "arco ribassato")})"
            : c.SlantedHeightRightMm is int hr
                ? $"{c.WidthMm} × {c.HeightMm} / {hr} mm (inclinata: altezza sinistra / destra)"
                : $"{c.WidthMm} × {c.HeightMm} mm"));

        if (system is not null)
            details.Add(new PrintDetailRow("Sistema", system.Name));

        if (frameProfile is not null)
            details.Add(new PrintDetailRow("Telaio", $"{frameProfile.Code} – {frameProfile.Description}"));

        if (sashProfile is not null)
            details.Add(new PrintDetailRow("Anta", $"{sashProfile.Code} – {sashProfile.Description}"));

        if (glazingBeadProfile is not null)
            details.Add(new PrintDetailRow("Fermavetro", $"{glazingBeadProfile.Code} – {glazingBeadProfile.Description}"));

        if (mullionProfile is not null)
            details.Add(new PrintDetailRow("Montante", $"{mullionProfile.Code} – {mullionProfile.Description}"));
        if (c.SashMullionProfileId is int sashMullionId && await _profileRepo.GetAsync(sashMullionId, ct) is { } sashMullion)
            details.Add(new PrintDetailRow("Traverso anta", $"{sashMullion.Code} – {sashMullion.Description}"));

        if (glass is not null)
            details.Add(new PrintDetailRow("Vetro", $"{glass.Code} – {glass.Description}"));

        if (finish is not null)
            details.Add(new PrintDetailRow("Finitura", $"{finish.Code} – {finish.Name}"));

        if (c.HandleHeightMm.HasValue)
            details.Add(new PrintDetailRow("Altezza maniglia", string.Format(It, "{0:0} mm", c.HandleHeightMm.Value)));

        var openingCache = new Dictionary<int, Opening?>();

        foreach (var sash in calc.Bom.Geometry.Sashes.OrderBy(s => s.Index))
        {
            var value = sash.Rect.IsSlanted
                ? string.Format(It, "{0:0} × {1:0} / {2:0} mm", sash.Rect.Width, sash.Rect.HeightLeft, sash.Rect.HeightRight)
                : string.Format(It, "{0:0} × {1:0} mm", sash.Rect.Width, sash.Rect.Height);

            if (!openingCache.ContainsKey(sash.OpeningId))
                openingCache[sash.OpeningId] = await _openingRepo.GetAsync(sash.OpeningId, ct);

            if (openingCache[sash.OpeningId] is { } opening)
                value += $" – {opening.Name}";

            if (sash.HasHandle)
                value += " – con maniglia";

            details.Add(new PrintDetailRow($"Anta {sash.Index}", value));
            if (sash.Lights.Count > 1)
                details.Add(new PrintDetailRow($"Vetri anta {sash.Index}", $"{sash.Lights.Count} sezioni"));
        }

        // Quote in asse di piantoni e traversi (telaio e ante)
        foreach (var axis in calc.Bom.Geometry.Axes)
        {
            var from = axis.IsVertical ? "da sinistra" : "dal basso";
            details.Add(new PrintDetailRow(axis.Label, string.Format(It, "{0:0.#} mm in asse {1}", axis.AxisMm, from)));
        }

        var materials = new List<PrintMaterialRow>();
        var profileCache = new Dictionary<int, Profile?>();

        foreach (var cut in calc.Bom.Cuts)
        {
            var roleLabel = GetRoleLabel(cut.Role);
            var description = roleLabel;

            if (!profileCache.ContainsKey(cut.ProfileId))
                profileCache[cut.ProfileId] = await _profileRepo.GetAsync(cut.ProfileId, ct);

            if (profileCache[cut.ProfileId] is { } profile)
                description += $" – {profile.Description}";

            materials.Add(new PrintMaterialRow(
                "Profilo",
                cut.Code,
                description,
                $"{cut.Quantity} pz",
                string.Format(It, "taglio {0:0.#} mm ({1:0.#}°/{2:0.#}°)", cut.CutLengthMm, cut.AngleStart, cut.AngleEnd)
                + (cut.BendRadiusMm is decimal br ? string.Format(It, ", curvato R {0:0} mm", br) : "")));
        }

        if (glass is not null)
        {
            foreach (var pane in calc.Bom.Glass)
            {
                materials.Add(new PrintMaterialRow(
                    "Vetro",
                    glass.Code,
                    glass.Description,
                    $"{pane.Quantity} pz",
                    pane.RadiusMm is decimal gr
                        ? string.Format(It, "{0:0.#} × {1:0.#} / {2:0.#} mm, arco R {3:0.#} mm, altezza massima {4:0.#} mm", pane.WidthMm, pane.HeightMm, pane.HeightRightMm ?? pane.HeightMm, gr, pane.MaxHeightMm)
                        : pane.IsShaped
                        ? string.Format(It, "{0:0.#} × {1:0.#} / {2:0.#} mm (sagomato)", pane.WidthMm, pane.HeightMm, pane.HeightRightMm)
                        : string.Format(It, "{0:0.#} × {1:0.#} mm", pane.WidthMm, pane.HeightMm)));
            }
        }

        foreach (var costLine in calc.CostLines)
        {
            if (costLine.Kind == "Ferramenta" && !costLine.Description.StartsWith("Art. "))
            {
                materials.Add(new PrintMaterialRow(
                    "Ferramenta",
                    "",
                    costLine.Description,
                    string.Format(It, "{0:0.##} {1}", costLine.Quantity, GetUnitLabel(costLine.Unit)),
                    ""));
            }
        }

        foreach (var accessoryId in c.AccessoryIds)
        {
            var accessory = await _accessoryRepo.GetAsync(accessoryId, ct);
            if (accessory is not null)
            {
                materials.Add(new PrintMaterialRow(
                    "Accessorio",
                    accessory.Code,
                    accessory.Name,
                    string.Format(It, "{0:0.##} {1}", accessory.QuantityFor(c.WidthMm, c.HeightMm, openingType?.Layout.CountSashes() ?? 0), accessory.QuantityUnit),
                    AccessorySizeText(accessory, c.WidthMm, c.HeightMm)));
            }
        }

        foreach (var costLine in calc.CostLines)
        {
            if (costLine.Kind == "Finitura")
            {
                materials.Add(new PrintMaterialRow(
                    "Finitura",
                    "",
                    costLine.Description,
                    string.Format(It, "{0:0.##} {1}", costLine.Quantity, GetUnitLabel(costLine.Unit)),
                    ""));
            }
        }

        var sashFaceMm = sashProfile?.Dimensions.FaceWidth ?? 75m;

        return new PositionPrintDetail(
            line.Id,
            calc.Bom.Geometry,
            sashFaceMm,
            c.HandleHeightMm,
            details,
            materials,
            calc.MaterialCost);
    }

    private static string GetRoleLabel(ProfileRole role) => role switch
    {
        ProfileRole.Frame => "Telaio",
        ProfileRole.Sash => "Anta",
        ProfileRole.Mullion => "Montante",
        ProfileRole.Transom => "Traverso",
        ProfileRole.GlazingBead => "Fermavetro",
        _ => role.ToString()
    };

    private static string GetUnitLabel(CostUnit unit) => unit switch
    {
        CostUnit.PerPiece => "pz",
        CostUnit.PerMeter => "m",
        CostUnit.PerKilogram => "kg",
        CostUnit.PerSquareMeter => "m²",
        _ => unit.ToString()
    };

    // Misura dell'accessorio (finestra + correzioni, più profondità se c'è)
    private static string AccessorySizeText(Accessory accessory, int widthMm, int heightMm)
    {
        try
        {
            var size = accessory.SizeFor(widthMm, heightMm);
            return size.DepthMm is decimal d
                ? string.Format(It, "{0:0.#} × {1:0.#} × {2:0.#} mm", size.WidthMm, size.HeightMm, d)
                : string.Format(It, "{0:0.#} × {1:0.#} mm", size.WidthMm, size.HeightMm);
        }
        catch (DomainException ex)
        {
            return ex.Message;
        }
    }
}
