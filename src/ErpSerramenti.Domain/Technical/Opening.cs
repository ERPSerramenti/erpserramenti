using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Technical;

/// <summary>
/// Apertura: una singola anta.
/// </summary>
public class Opening : Entity
{
    /// <summary>Codice univoco dell'apertura (max 20 caratteri).</summary>
    public string Code { get; private set; } = null!;

    /// <summary>Nome descrittivo dell'apertura (max 100 caratteri).</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Categoria dell'apertura.</summary>
    public OpeningCategory Category { get; private set; }

    /// <summary>Movimento dell'apertura.</summary>
    public OpeningMovement Movement { get; private set; }

    /// <summary>Indica se l'apertura ha una maniglia.</summary>
    public bool HasHandle { get; private set; }

    /// <summary>Lato della maniglia (null se senza maniglia).</summary>
    public SashSide? HandleSide { get; private set; }

    /// <summary>Lato delle cerniere.</summary>
    public SashSide HingeSide { get; private set; }

    /// <summary>Indica se l'apertura è attiva.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Costruttore privato per EF Core.</summary>
    private Opening() { }

    /// <summary>
    /// Crea una nuova apertura.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nome descrittivo (max 100 caratteri).</param>
    /// <param name="category">Categoria dell'apertura.</param>
    /// <param name="movement">Movimento dell'apertura.</param>
    /// <param name="hasHandle">True se l'apertura ha una maniglia.</param>
    /// <param name="handleSide">Lato della maniglia (null se senza maniglia).</param>
    /// <param name="hingeSide">Lato delle cerniere.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public Opening(string code, string name, OpeningCategory category, OpeningMovement movement, bool hasHandle, SashSide? handleSide, SashSide hingeSide)
    {
        Update(code, name, category, movement, hasHandle, handleSide, hingeSide);
    }

    /// <summary>
    /// Aggiorna i dati dell'apertura.
    /// </summary>
    /// <param name="code">Codice univoco (max 20 caratteri).</param>
    /// <param name="name">Nome descrittivo (max 100 caratteri).</param>
    /// <param name="category">Categoria dell'apertura.</param>
    /// <param name="movement">Movimento dell'apertura.</param>
    /// <param name="hasHandle">True se l'apertura ha una maniglia.</param>
    /// <param name="handleSide">Lato della maniglia (null se senza maniglia).</param>
    /// <param name="hingeSide">Lato delle cerniere.</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void Update(string code, string name, OpeningCategory category, OpeningMovement movement, bool hasHandle, SashSide? handleSide, SashSide hingeSide)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Il codice è obbligatorio.");
        if (code.Trim().Length > 20)
            throw new DomainException("Il codice non può superare 20 caratteri.");
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Il nome è obbligatorio.");
        if (name.Trim().Length > 100)
            throw new DomainException("Il nome non può superare 100 caratteri.");

        if (hasHandle && handleSide is null)
            throw new DomainException("Indica il lato maniglia.");

        if (!hasHandle)
            handleSide = null;

        if (hasHandle && handleSide == hingeSide)
            throw new DomainException("Il lato maniglia non può coincidere con il lato cerniere.");

        if (movement == OpeningMovement.Fixed && hasHandle)
            throw new DomainException("Un'apertura fissa non ha maniglia.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Category = category;
        Movement = movement;
        HasHandle = hasHandle;
        HandleSide = handleSide;
        HingeSide = hingeSide;
    }

    /// <summary>
    /// Attiva l'apertura.
    /// </summary>
    public void Activate() => IsActive = true;

    /// <summary>
    /// Disattiva l'apertura.
    /// </summary>
    public void Deactivate() => IsActive = false;
}
