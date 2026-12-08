namespace ErpSerramenti.Desktop.ViewModels;

/// <summary>
/// Rappresenta una voce del modulo principale dell'applicazione.
/// </summary>
/// <param name="Key">Chiave univoca del modulo.</param>
/// <param name="Title">Il titolo del modulo.</param>
/// <param name="Description">La descrizione del modulo.</param>
public sealed record ModuleItem(string Key, string Title, string Description);
