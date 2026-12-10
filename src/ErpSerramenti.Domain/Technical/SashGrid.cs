using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Divisioni dentro un'anta: piantoni e traversi dell'anta che la dividono in più vetri.
/// I traversi vanno da parte a parte; i piantoni stanno tra un traverso e l'altro.
/// </summary>
public sealed class SashGrid
{
    /// <summary>Numero di piantoni (divisioni verticali) dell'anta.</summary>
    public int Mullions { get; set; }

    /// <summary>Numero di traversi (divisioni orizzontali) dell'anta.</summary>
    public int Transoms { get; set; }

    /// <summary>Vero se l'anta ha almeno una divisione.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasDividers => Mullions > 0 || Transoms > 0;

    /// <summary>Copia della divisione.</summary>
    public SashGrid Clone() => new() { Mullions = Mullions, Transoms = Transoms };

    /// <summary>Controlla i limiti delle divisioni.</summary>
    public void Validate()
    {
        if (Mullions is < 0 or > 4 || Transoms is < 0 or > 4)
            throw new DomainException("Un'anta può avere da 0 a 4 piantoni e da 0 a 4 traversi.");
    }
}
