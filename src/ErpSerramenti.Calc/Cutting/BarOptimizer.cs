namespace ErpSerramenti.Calc.Cutting;

/// <summary>Rappresenta un pezzo da tagliare con le sue caratteristiche geometriche.</summary>
/// <param name="Label">Etichetta descrittiva del pezzo.</param>
/// <param name="LengthMm">Lunghezza di taglio punta-punta in millimetri.</param>
/// <param name="AngleStart">Angolo di taglio iniziale in gradi (tipicamente 45 o 90).</param>
/// <param name="AngleEnd">Angolo di taglio finale in gradi (tipicamente 45 o 90).</param>
public sealed record CutPiece(string Label, decimal LengthMm, decimal AngleStart, decimal AngleEnd);

/// <summary>Parametri di configurazione per l'ottimizzazione del taglio.</summary>
/// <param name="BladeKerfMm">Spessore della lama di taglio in millimetri.</param>
/// <param name="HeadTrimMm">Lunghezza di testa da scartare all'inizio della barra in millimetri.</param>
/// <param name="MinReusableOffcutMm">Lunghezza minima perché un ritaglio sia considered riutilizzabile.</param>
public sealed record CuttingSettings(decimal BladeKerfMm = 3m, decimal HeadTrimMm = 10m, decimal MinReusableOffcutMm = 500m);

/// <summary>Rappresenta un pezzo posizionato su una barra con la sua posizione di inizio.</summary>
/// <param name="Piece">Il pezzo da tagliare.</param>
/// <param name="StartMm">Posizione di inizio del pezzo dall'inizio della barra in millimetri.</param>
public sealed record PlacedPiece(CutPiece Piece, decimal StartMm);

/// <summary>Rappresenta una barra ottimizzata con tutti i pezzi posizionati.</summary>
/// <param name="Number">Numero progressivo della barra.</param>
/// <param name="BarLengthMm">Lunghezza totale della barra in millimetri.</param>
/// <param name="Pieces">Lista dei pezzi posizionati sulla barra.</param>
/// <param name="UsedMm">Somma delle lunghezze dei pezzi posizionati.</param>
/// <param name="OffcutMm">Lunghezza residua a fine barra dopo l'ultimo taglio.</param>
/// <param name="OffcutReusable">True se l'offcut è sufficientemente lungo per essere riutilizzato.</param>
public sealed record OptimizedBar(int Number, decimal BarLengthMm, IReadOnlyList<PlacedPiece> Pieces, decimal UsedMm, decimal OffcutMm, bool OffcutReusable);

/// <summary>Rappresenta il piano di taglio completo con tutte le barre ottimizzate.</summary>
/// <param name="BarLengthMm">Lunghezza standard delle barre in millimetri.</param>
/// <param name="Bars">Lista delle barre ottimizzate.</param>
/// <param name="Unplaceable">Lista dei pezzi che non possono essere tagliati su barre di questa lunghezza.</param>
public sealed record CuttingPlan(decimal BarLengthMm, IReadOnlyList<OptimizedBar> Bars, IReadOnlyList<CutPiece> Unplaceable)
{
    /// <summary>Numero totale di barre utilizzate.</summary>
    public int BarCount => Bars.Count;

    /// <summary>Somma totale delle lunghezze dei pezzi su tutte le barre.</summary>
    public decimal TotalUsedMm => Bars.Sum(b => b.UsedMm);

    /// <summary>Spreco totale: barre meno pezzi meno offcut riutilizzabili.</summary>
    public decimal TotalWasteMm => BarCount * BarLengthMm - TotalUsedMm - Bars.Where(b => b.OffcutReusable).Sum(b => b.OffcutMm);

    /// <summary>Percentuale di spreco rispetto alla lunghezza totale delle barre.</summary>
    public decimal WastePercent => BarCount == 0 ? 0 : TotalWasteMm / (BarCount * BarLengthMm) * 100;
}

/// <summary>Ottimizzatore per il taglio di barre di profilo (troncatrice).</summary>
public static class BarOptimizer
{
    /// <summary>Ottimizza il taglio di una lista di pezzi su barre di lunghezza fissa.</summary>
    /// <param name="pieces">Lista dei pezzi da tagliare.</param>
    /// <param name="barLengthMm">Lunghezza delle barre disponibili in millimetri.</param>
    /// <param name="settings">Parametri di configurazione del taglio.</param>
    /// <returns>Il piano di taglio ottimizzato.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Se barLengthMm è minore o uguale a zero.</exception>
    public static CuttingPlan Optimize(IReadOnlyList<CutPiece> pieces, decimal barLengthMm, CuttingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(settings);

        if (barLengthMm <= 0)
            throw new ArgumentOutOfRangeException(nameof(barLengthMm), "La lunghezza della barra deve essere maggiore di zero.");

        decimal usableLength = barLengthMm - settings.HeadTrimMm;
        decimal pieceWithKerf(CutPiece p) => p.LengthMm + settings.BladeKerfMm;

        var (placeable, unplaceable) = pieces
            .OrderByDescending(p => p.LengthMm)
            .ThenBy(p => p.Label, StringComparer.Ordinal)
            .Partition(p => pieceWithKerf(p) <= usableLength);

        var bars = new List<List<CutPiece>>();
        var remainingSpace = new List<decimal>();

        foreach (var piece in placeable)
        {
            decimal needed = pieceWithKerf(piece);
            int bestIdx = -1;
            decimal bestSpace = decimal.MaxValue;

            for (int i = 0; i < bars.Count; i++)
            {
                if (remainingSpace[i] >= needed && remainingSpace[i] < bestSpace)
                {
                    bestSpace = remainingSpace[i];
                    bestIdx = i;
                }
            }

            if (bestIdx >= 0)
            {
                bars[bestIdx].Add(piece);
                remainingSpace[bestIdx] -= needed;
            }
            else
            {
                bars.Add([piece]);
                remainingSpace.Add(usableLength - needed);
            }
        }

        for (int pass = 0; pass < 50 && bars.Count > 1; pass++)
        {
            bool removed = false;

            var indexed = bars
                .Select((pieces, idx) => (Idx: idx, Pieces: pieces, Used: pieces.Sum(pieceWithKerf)))
                .OrderBy(x => x.Used)
                .ToList();

            foreach (var candidate in indexed)
            {
                if (removed) break;

                var otherBars = bars
                    .Where((_, i) => i != candidate.Idx)
                    .Select(p => new List<CutPiece>(p))
                    .ToList();

                var otherSpace = otherBars
                    .Select(b => usableLength - b.Sum(pieceWithKerf))
                    .ToList();

                bool allFit = true;
                var sortedCandidate = candidate.Pieces
                    .OrderByDescending(p => p.LengthMm)
                    .ThenBy(p => p.Label, StringComparer.Ordinal)
                    .ToList();

                foreach (var piece in sortedCandidate)
                {
                    decimal needed = pieceWithKerf(piece);
                    int bestIdx = -1;
                    decimal bestSpace = decimal.MaxValue;

                    for (int i = 0; i < otherBars.Count; i++)
                    {
                        if (otherSpace[i] >= needed && otherSpace[i] < bestSpace)
                        {
                            bestSpace = otherSpace[i];
                            bestIdx = i;
                        }
                    }

                    if (bestIdx >= 0)
                    {
                        otherBars[bestIdx].Add(piece);
                        otherSpace[bestIdx] -= needed;
                    }
                    else
                    {
                        allFit = false;
                        break;
                    }
                }

                if (allFit)
                {
                    bars = otherBars;
                    removed = true;
                }
            }

            if (!removed) break;
        }

        var optimizedBars = bars
            .Select(pieces => pieces
                .OrderByDescending(p => p.LengthMm)
                .ThenBy(p => p.Label, StringComparer.Ordinal)
                .ToList())
            .OrderByDescending(pieces => pieces.Sum(pieceWithKerf))
            .Select((pieces, idx) =>
            {
                decimal used = pieces.Sum(pieceWithKerf);
                decimal offcut = Math.Max(0, barLengthMm - settings.HeadTrimMm - used);
                var placed = new List<PlacedPiece>();
                decimal offset = settings.HeadTrimMm;

                foreach (var piece in pieces)
                {
                    placed.Add(new PlacedPiece(piece, offset));
                    offset += pieceWithKerf(piece);
                }

                return new OptimizedBar(
                    idx + 1,
                    barLengthMm,
                    placed,
                    pieces.Sum(p => p.LengthMm),
                    offcut,
                    offcut >= settings.MinReusableOffcutMm);
            })
            .ToList();

        return new CuttingPlan(barLengthMm, optimizedBars, unplaceable.ToList());
    }
}

/// <summary>Estensioni interne per la partizione di collezioni.</summary>
internal static class CollectionExtensions
{
    /// <summary>Divide una sequenza in due gruppi in base a un predicato.</summary>
    public static (List<T> First, List<T> Second) Partition<T>(this IEnumerable<T> source, Func<T, bool> predicate)
    {
        var first = new List<T>();
        var second = new List<T>();
        foreach (var item in source)
        {
            if (predicate(item)) first.Add(item);
            else second.Add(item);
        }
        return (first, second);
    }
}
