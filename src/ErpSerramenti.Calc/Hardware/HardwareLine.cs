namespace ErpSerramenti.Calc.Hardware;

/// <summary>
/// Riga di ferramenta risolta con articolo e quantità.
/// </summary>
public sealed record HardwareLine(int ArticleId, decimal Quantity);
