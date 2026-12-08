namespace ErpSerramenti.Domain.Common;

/// <summary>
/// Classe base per tutte le entità del dominio.
/// Fornisce un identificatore univoco e una versione per la concorrenza ottimistica.
/// </summary>
public abstract class Entity
{
    /// <summary>
    /// Identificatore univoco dell'entità.
    /// </summary>
    public int Id { get; protected set; }

    /// <summary>
    /// Versione dell'entità per la concorrenza ottimistica.
    /// Incrementata dall'infrastruttura a ogni salvataggio.
    /// </summary>
    public uint Version { get; set; }
}
