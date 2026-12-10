using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Zona del telaio, serializzabile in JSON.
/// </summary>
public sealed class FrameZone
{
    /// <summary>Tipo di zona.</summary>
    public ZoneKind Kind { get; set; } = ZoneKind.Leaf;

    /// <summary>Peso della parte rispetto alle sorelle (le misure si dividono in proporzione ai pesi).</summary>
    public decimal Weight { get; set; } = 1;

    /// <summary>Figlie della zona (per zone divise).</summary>
    public List<FrameZone> Children { get; set; } = new();

    /// <summary>Identificativi delle aperture (solo per Leaf, da sinistra a destra; vuota = vetro fisso).</summary>
    public List<int> OpeningIds { get; set; } = new();

    /// <summary>Indice 0-based dell'anta che sormonta le altre (solo per Leaf con 2+ aperture; null = quella con la maniglia).</summary>
    public int? OverlappingIndex { get; set; }

    /// <summary>
    /// Divisioni interne di ogni anta della zona, nello stesso ordine di <see cref="OpeningIds"/>.
    /// Se manca un elemento l'anta non ha divisioni.
    /// </summary>
    public List<SashGrid> SashGrids { get; set; } = new();

    /// <summary>Divisioni dell'anta in posizione <paramref name="index"/> della zona (null se non divisa).</summary>
    public SashGrid? GridAt(int index) =>
        index >= 0 && index < SashGrids.Count && SashGrids[index].HasDividers ? SashGrids[index] : null;

    /// <summary>
    /// Crea una zona foglia con le aperture specificate.
    /// </summary>
    /// <param name="openingIds">Identificativi delle aperture.</param>
    /// <returns>Una nuova istanza di <see cref="FrameZone"/>.</returns>
    public static FrameZone Leaf(params int[] openingIds) => new()
    {
        Kind = ZoneKind.Leaf,
        OpeningIds = openingIds.ToList()
    };

    /// <summary>
    /// Crea una zona divisa (piantoni o traversi) con le parti specificate.
    /// </summary>
    /// <param name="kind">Tipo di divisione (Mullions o Transoms).</param>
    /// <param name="parts">Le parti della divisione (almeno 2).</param>
    /// <returns>Una nuova istanza di <see cref="FrameZone"/>.</returns>
    /// <exception cref="DomainException">Se il tipo non è valido o ci sono meno di 2 parti.</exception>
    public static FrameZone Split(ZoneKind kind, params FrameZone[] parts)
    {
        if (kind is not (ZoneKind.Mullions or ZoneKind.Transoms))
            throw new DomainException("La divisione deve essere di tipo Mullions o Transoms.");
        if (parts.Length < 2)
            throw new DomainException("Una zona divisa deve avere almeno 2 parti.");

        return new FrameZone
        {
            Kind = kind,
            Children = parts.ToList()
        };
    }

    /// <summary>
    /// Conta ricorsivamente il numero di ante (aperture).
    /// </summary>
    /// <returns>Numero totale di aperture.</returns>
    public int CountSashes()
    {
        int count = OpeningIds.Count;
        foreach (var child in Children)
            count += child.CountSashes();
        return count;
    }

    /// <summary>
    /// Restituisce tutti gli identificativi delle aperture in modo ricorsivo (con eventuali ripetizioni).
    /// </summary>
    /// <returns>Enumeratore di identificativi.</returns>
    public IEnumerable<int> AllOpeningIds()
    {
        foreach (var id in OpeningIds)
            yield return id;
        foreach (var child in Children)
            foreach (var id in child.AllOpeningIds())
                yield return id;
    }

    /// <summary>
    /// Conta il numero di divisori (piantoni o traversi) in modo ricorsivo.
    /// </summary>
    /// <returns>Numero totale di divisori.</returns>
    public int CountDividers()
    {
        int count = 0;
        if (Children.Count > 0)
        {
            count += Children.Count - 1;
            foreach (var child in Children)
                count += child.CountDividers();
        }
        return count;
    }

    /// <summary>
    /// Crea una copia profonda di questa zona.
    /// </summary>
    /// <returns>Una nuova istanza clonata.</returns>
    public FrameZone Clone()
    {
        return new FrameZone
        {
            Kind = Kind,
            Weight = Weight,
            Children = Children.Select(c => c.Clone()).ToList(),
            OpeningIds = new List<int>(OpeningIds),
            OverlappingIndex = OverlappingIndex,
            SashGrids = SashGrids.Select(g => g.Clone()).ToList()
        };
    }

    /// <summary>
    /// Trova una zona per percorso (path).
    /// </summary>
    /// <param name="path">Percorso: "" per la radice, indici separati da '.' (es. "1.0").</param>
    /// <returns>La zona trovata oppure null.</returns>
    public FrameZone? FindByPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return this;

        var parts = path.Split('.');
        FrameZone current = this;

        foreach (var part in parts)
        {
            if (!int.TryParse(part, out var index))
                return null;
            if (index < 0 || index >= current.Children.Count)
                return null;
            current = current.Children[index];
        }

        return current;
    }

    /// <summary>
    /// Valida la struttura della zona.
    /// </summary>
    /// <exception cref="DomainException">Se la struttura non è valida.</exception>
    public void Validate()
    {
        Validate(0);
    }

    private void Validate(int depth)
    {
        if (depth > 4)
            throw new DomainException("La profondità del layout non può superare 4 livelli.");

        if (Weight <= 0)
            throw new DomainException("Il peso della zona deve essere maggiore di zero.");

        if (Kind == ZoneKind.Leaf)
        {
            if (Children.Count > 0)
                throw new DomainException("Una zona foglia non può avere figli.");

            if (OpeningIds.Count > 6)
                throw new DomainException("Una zona non può contenere più di 6 aperture.");

            if (OverlappingIndex.HasValue && (OverlappingIndex.Value < 0 || OverlappingIndex.Value >= OpeningIds.Count))
                throw new DomainException("L'indice di sovrapposizione è fuori dall'intervallo delle aperture.");
            if (SashGrids.Count > OpeningIds.Count)
                throw new DomainException("Ci sono divisioni per ante che la zona non ha.");
            foreach (var grid in SashGrids)
                grid.Validate();
        }
        else
        {
            if (OpeningIds.Count > 0)
                throw new DomainException("Una zona divisa non può contenere aperture direttamente.");

            if (Children.Count < 2)
                throw new DomainException("Una zona divisa deve avere almeno 2 figli.");

            foreach (var child in Children)
                child.Validate(depth + 1);
        }

        if (CountSashes() > 12)
            throw new DomainException("Il layout non può contenere più di 12 ante in totale.");
    }
}
