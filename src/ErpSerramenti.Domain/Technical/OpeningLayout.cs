using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Layout di apertura all'interno di un tipo di apertura.
/// Definisce la disposizione delle ante e la presenza della maniglia.
/// </summary>
public class OpeningLayout : Entity
{
    /// <summary>
    /// Chiave esterna del tipo di apertura di appartenenza.
    /// </summary>
    public int OpeningTypeId { get; private set; }

    /// <summary>
    /// Codice univoco del layout all'interno del tipo (max 20 caratteri).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Descrizione del layout (max 100 caratteri).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Lato dell'anta principale vista dall'interno.
    /// </summary>
    public HandSide MainSashSide { get; private set; }

    /// <summary>
    /// Indica se il layout prevede la maniglia.
    /// </summary>
    public bool WithHandle { get; private set; }

    /// <summary>
    /// Costruttore per EF Core.
    /// </summary>
    private OpeningLayout() { }

    /// <summary>
    /// Crea un nuovo layout di apertura per il tipo specificato.
    /// </summary>
    /// <param name="openingType">Tipo di apertura di appartenenza.</param>
    /// <param name="code">Codice del layout (max 20 caratteri).</param>
    /// <param name="name">Descrizione del layout (max 100 caratteri).</param>
    /// <param name="mainSashSide">Lato dell'anta principale.</param>
    /// <param name="withHandle">Indica se il layout prevede maniglia.</param>
    internal OpeningLayout(OpeningType openingType, string code, string name, HandSide mainSashSide, bool withHandle)
    {
        OpeningTypeId = openingType.Id;
        Code = code;
        Name = name;
        MainSashSide = mainSashSide;
        WithHandle = withHandle;
    }
}
