namespace ErpSerramenti.Domain.Identity;

/// <summary>
/// Ruoli disponibili nell'applicazione.
/// </summary>
public enum UserRole
{
    /// <summary>Amministratore: accesso completo a tutte le funzionalità.</summary>
    Administrator,

    /// <summary>Ufficio commerciale: gestione preventivi, ordini e clienti.</summary>
    Office,

    /// <summary>Ufficio tecnico: progettazione, distinte base e listini.</summary>
    Technical,

    /// <summary>Produzione: gestione commesse di produzione e avanzamento.</summary>
    Production,

    /// <summary>Sola lettura: accesso in consultazione senza modifiche.</summary>
    ReadOnly
}
