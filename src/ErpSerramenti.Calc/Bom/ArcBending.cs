namespace ErpSerramenti.Calc.Bom;

/// <summary>
/// Descrive un pezzo curvo (telaio, anta o fermavetro) di un serramento ad arco.
/// </summary>
/// <param name="OuterRadiusMm">Raggio del bordo esterno del pezzo in millimetri.</param>
/// <param name="InnerRadiusMm">Raggio del bordo interno del pezzo in millimetri.</param>
/// <param name="AngleDeg">Ampiezza angolare dell'arco in gradi sessagesimali.</param>
/// <param name="ChordMm">Lunghezza della corda sul bordo esterno in millimetri.</param>
/// <param name="RiseMm">Altezza della freccia sul bordo esterno in millimetri.</param>
/// <param name="OuterLengthMm">Lunghezza d'arco sul bordo esterno in millimetri.</param>
/// <param name="InnerLengthMm">Lunghezza d'arco sul bordo interno in millimetri.</param>
/// <param name="InnerChordMm">Lunghezza della corda sul bordo interno in millimetri.</param>
/// <param name="InnerRiseMm">Altezza della freccia sul bordo interno in millimetri.</param>
public sealed record ArcPiece(
    decimal OuterRadiusMm,
    decimal InnerRadiusMm,
    decimal AngleDeg,
    decimal ChordMm,
    decimal RiseMm,
    decimal OuterLengthMm,
    decimal InnerLengthMm,
    decimal InnerChordMm,
    decimal InnerRiseMm);

/// <summary>
/// Dati per la composizione di un arco in legno con segmenti (tronchetti) incollati.
/// </summary>
/// <param name="Count">Numero di tronchetti necessari.</param>
/// <param name="SegmentAngleDeg">Ampiezza angolare di ogni segmento in gradi.</param>
/// <param name="BlankLengthMm">Lunghezza del tronchetto grezzo (corda esterna del segmento) in millimetri.</param>
/// <param name="BlankWidthMm">Larghezza minima della tavola necessaria in millimetri.</param>
/// <param name="EndCutAngleDeg">Angolo del taglio di testa rispetto alla squadra in gradi.</param>
public sealed record WoodSegments(
    int Count,
    decimal SegmentAngleDeg,
    decimal BlankLengthMm,
    decimal BlankWidthMm,
    decimal EndCutAngleDeg);

/// <summary>
/// Calcoli geometrici per pezzi curvi: descrizione dell'arco, segmentazione per il legno, generazione punti.
/// </summary>
public static class ArcBending
{
    /// <summary>
    /// Descrive un pezzo curvo a partire dal raggio esterno, della lunghezza d'arco e della larghezza del profilo.
    /// </summary>
    /// <param name="outerRadiusMm">Raggio del bordo esterno in millimetri.</param>
    /// <param name="lengthMm">Lunghezza netta d'arco sul bordo esterno in millimetri.</param>
    /// <param name="faceWidthMm">Larghezza in vista del profilo in millimetri.</param>
    /// <returns>Un <see cref="ArcPiece"/> con tutte le misure dell'arco.</returns>
    /// <exception cref="ArgumentException">Se i parametri non sono validi.</exception>
    public static ArcPiece Describe(decimal outerRadiusMm, decimal lengthMm, decimal faceWidthMm)
    {
        if (outerRadiusMm <= 0m || lengthMm <= 0m || faceWidthMm <= 0m)
            throw new ArgumentException("I valori devono essere positivi.");

        if (outerRadiusMm <= faceWidthMm)
            throw new ArgumentException("Il raggio deve essere maggiore della larghezza del profilo.");

        double theta = (double)lengthMm / (double)outerRadiusMm;

        if (theta > 2.0 * Math.PI)
            throw new ArgumentException("Il pezzo è più lungo di un cerchio intero.");

        decimal r = outerRadiusMm - faceWidthMm;

        double halfTheta = theta / 2.0;
        double sinHalf = Math.Sin(halfTheta);
        double cosHalf = Math.Cos(halfTheta);

        decimal chord = Round1(2m * outerRadiusMm * (decimal)sinHalf);
        decimal rise = Round1(outerRadiusMm * (1m - (decimal)cosHalf));
        decimal innerLength = Round1(r * (decimal)theta);
        decimal innerChord = Round1(2m * r * (decimal)sinHalf);
        decimal innerRise = Round1(r * (1m - (decimal)cosHalf));
        decimal angleDeg = Round1((decimal)(theta * 180.0 / Math.PI));

        return new ArcPiece(
            OuterRadiusMm: Round1(outerRadiusMm),
            InnerRadiusMm: Round1(r),
            AngleDeg: angleDeg,
            ChordMm: chord,
            RiseMm: rise,
            OuterLengthMm: Round1(lengthMm),
            InnerLengthMm: innerLength,
            InnerChordMm: innerChord,
            InnerRiseMm: innerRise);
    }

    /// <summary>
    /// Calcola i segmenti (tronchetti) necessari per comporre un arco in legno.
    /// </summary>
    /// <param name="p">Descrizione dell'arco.</param>
    /// <param name="maxSegmentAngleDeg">Angolo massimo per segmento in gradi (default 30°).</param>
    /// <returns>Un <see cref="WoodSegments"/> con i dati per il taglio.</returns>
    public static WoodSegments Segments(ArcPiece p, decimal maxSegmentAngleDeg = 30m)
    {
        int n = (int)Math.Ceiling((double)(p.AngleDeg / maxSegmentAngleDeg));
        if (n < 1) n = 1;

        decimal segmentAngleDeg = p.AngleDeg / n;
        double phiRad = (double)(segmentAngleDeg / 2m) * Math.PI / 180.0;

        decimal blankLength = Round1(2m * p.OuterRadiusMm * (decimal)Math.Sin(phiRad));
        decimal blankWidth = Round1(p.OuterRadiusMm - p.InnerRadiusMm * (decimal)Math.Cos(phiRad));
        decimal endCutAngle = Round1(segmentAngleDeg / 2m);

        return new WoodSegments(
            Count: n,
            SegmentAngleDeg: Round1(segmentAngleDeg),
            BlankLengthMm: blankLength,
            BlankWidthMm: blankWidth,
            EndCutAngleDeg: endCutAngle);
    }

    /// <summary>
    /// Genera i punti di un arco centrato in (0,0), simmetrico rispetto all'asse Y verso l'alto.
    /// </summary>
    /// <param name="radiusMm">Raggio dell'arco in millimetri.</param>
    /// <param name="angleDeg">Ampiezza totale dell'arco in gradi.</param>
    /// <param name="segments">Numero di segmenti per l'approssimazione (default 120).</param>
    /// <returns>Lista di <paramref name="segments"/>+1 punti (X, Y) in millimetri.</returns>
    public static IReadOnlyList<(decimal X, decimal Y)> ArcPoints(decimal radiusMm, decimal angleDeg, int segments = 120)
    {
        var points = new List<(decimal X, decimal Y)>(segments + 1);
        decimal halfAngle = angleDeg / 2m;

        for (int i = 0; i <= segments; i++)
        {
            decimal t = (decimal)i / segments;
            decimal a = -halfAngle + t * angleDeg;
            double aRad = (double)a * Math.PI / 180.0;

            decimal x = Round2(radiusMm * (decimal)Math.Sin(aRad));
            decimal y = Round2(radiusMm * (decimal)Math.Cos(aRad));

            points.Add((x, y));
        }

        return points;
    }

    private static decimal Round1(decimal value) =>
        Math.Round(value, 1, MidpointRounding.AwayFromZero);

    private static decimal Round2(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
