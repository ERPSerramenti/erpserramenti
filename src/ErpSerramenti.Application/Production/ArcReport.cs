using ErpSerramenti.Application.Organization;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Domain.Sales;
using ErpSerramenti.Domain.Parties;
using ErpSerramenti.Domain.Organization;
using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Production;

/// <summary>Rappresenta una riga del report di arcatura con i dati geometrici dell'arco.</summary>
public sealed record ArcReportRow(
    string Position,
    string Code,
    string Description,
    string Role,
    int Quantity,
    ProfileMaterial Material,
    decimal FaceWidthMm,
    ArcPiece Arc,
    WoodSegments? Wood)
{
    /// <summary>Indica se il materiale è in legno o legno-alluminio.</summary>
    public bool IsWood => Material is ProfileMaterial.Wood or ProfileMaterial.WoodAluminium;

    /// <summary>Etichetta descrittiva del materiale in italiano.</summary>
    public string MaterialLabel => Material switch
    {
        ProfileMaterial.Aluminium => "Alluminio",
        ProfileMaterial.Pvc => "PVC",
        ProfileMaterial.Wood => "Legno",
        ProfileMaterial.WoodAluminium => "Legno-alluminio",
        _ => Material.ToString()
    };
}

/// <summary>Report completo delle arcature per un ordine di vendita.</summary>
public sealed record ArcReport(
    SalesDocument Document,
    Party Customer,
    CompanyProfile? Company,
    IReadOnlyList<ArcReportRow> Rows,
    IReadOnlyList<string> Warnings);

/// <summary>Interfaccia per il rendering PDF di un report di arcatura.</summary>
public interface IArcReportPdfRenderer
{
    /// <summary>Genera il PDF del report specificato.</summary>
    /// <param name="report">Il report da convertire.</param>
    /// <returns>I byte del documento PDF.</returns>
    byte[] Render(ArcReport report);
}
