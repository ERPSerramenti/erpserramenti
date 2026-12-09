using ErpSerramenti.Calc.Bom;
using ErpSerramenti.Calc.Costing;
using ErpSerramenti.Calc.Hardware;

namespace ErpSerramenti.Application.Positions;

/// <summary>
/// Risultato del calcolo di una posizione.
/// </summary>
/// <param name="Bom">Il risultato del calcolo del distinta base.</param>
/// <param name="Hardware">Le righe della ferramenta.</param>
/// <param name="CostLines">Le righe di costo dei materiali.</param>
/// <param name="MaterialCost">Il costo materiali totale.</param>
/// <param name="Warnings">Eventuali avvisi generati durante il calcolo.</param>
public sealed record PositionCalculation(
    BomResult Bom,
    IReadOnlyList<HardwareLine> Hardware,
    IReadOnlyList<CostLine> CostLines,
    decimal MaterialCost,
    IReadOnlyList<string> Warnings);
