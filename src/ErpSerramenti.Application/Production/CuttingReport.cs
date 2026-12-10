using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Cutting;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Parties;

namespace ErpSerramenti.Application.Production;

/// <summary>Riga della distinta di taglio per un singolo profilo.</summary>
public sealed record CutListRow(
    string Position,
    string Role,
    decimal LengthMm,
    decimal AngleStart,
    decimal AngleEnd,
    int Quantity);

/// <summary>Gruppo di tagli relativo a un profilo, con il piano di ottimizzazione delle barre.</summary>
public sealed record CuttingProfileGroup(
    int ProfileId,
    string Code,
    string Description,
    decimal BarLengthMm,
    CuttingPlan Plan,
    IReadOnlyList<CutListRow> Cuts);

/// <summary>Report di taglio completo per un documento di vendita.</summary>
public sealed record CuttingReport(
    SalesDocument Document,
    Party Customer,
    CompanyProfile? Company,
    CuttingSettings Settings,
    IReadOnlyList<CuttingProfileGroup> Profiles,
    IReadOnlyList<string> Warnings);
