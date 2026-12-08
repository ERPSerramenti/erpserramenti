using ErpSerramenti.Domain.Common;

namespace ErpSerramenti.Domain.Catalog;

/// <summary>
/// Rappresenta una finitura (colore/trattamento superficiale) applicabile ai profili.
/// </summary>
public class Finish : Entity
{
    private const int MaxCodeLength = 20;
    private const int MaxNameLength = 100;
    private const int MaxColorReferenceLength = 50;
    private const decimal MaxSalesSurchargePercent = 1000m;

    /// <summary>
    /// Codice univoco della finitura (normalizzato in maiuscolo, max 20 caratteri).
    /// </summary>
    public string Code { get; private set; } = null!;

    /// <summary>
    /// Descrizione della finitura (max 100 caratteri).
    /// </summary>
    public string Name { get; private set; } = null!;

    /// <summary>
    /// Tipologia di finitura superficiale.
    /// </summary>
    public FinishType Type { get; private set; }

    /// <summary>
    /// Lato di applicazione della finitura.
    /// </summary>
    public FinishSide Side { get; private set; }

    /// <summary>
    /// Riferimento colore (es. "RAL 9010" o codice pellicola), opzionale, max 50 caratteri.
    /// </summary>
    public string? ColorReference { get; private set; }

    /// <summary>
    /// Unità di misura del costo (solo PerMeter o PerKilogram).
    /// </summary>
    public CostUnit CostUnit { get; private set; }

    /// <summary>
    /// Costo della finitura per l'unità di misura indicata.
    /// </summary>
    public decimal CostAmount { get; private set; }

    /// <summary>
    /// Maggiorazione di vendita espressa in percentuale (0–1000).
    /// </summary>
    public decimal SalesSurchargePercent { get; private set; }

    /// <summary>
    /// Indica se la finitura è attiva nel catalogo.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Costruttore privato richiesto da EF Core per il materializing.
    /// </summary>
    private Finish() { }

    /// <summary>
    /// Crea una nuova finitura con i parametri specificati.
    /// </summary>
    /// <param name="code">Codice univoco della finitura.</param>
    /// <param name="name">Descrizione della finitura.</param>
    /// <param name="type">Tipologia di finitura.</param>
    /// <param name="side">Lato di applicazione.</param>
    /// <param name="colorReference">Riferimento colore opzionale.</param>
    /// <param name="costUnit">Unità di costo (PerMeter o PerKilogram).</param>
    /// <param name="costAmount">Costo per unità (≥ 0).</param>
    /// <param name="salesSurchargePercent">Maggiorazione di vendita in percentuale (0–1000).</param>
    /// <exception cref="DomainException">Se uno dei parametri non è valido.</exception>
    public Finish(
        string code,
        string name,
        FinishType type,
        FinishSide side,
        string? colorReference,
        CostUnit costUnit,
        decimal costAmount,
        decimal salesSurchargePercent)
    {
        Code = ValidateCode(code);
        Name = ValidateName(name);
        Type = type;
        Side = side;
        ColorReference = ValidateColorReference(colorReference);
        ValidateCostUnit(costUnit);
        CostUnit = costUnit;
        ValidateCostAmount(costAmount);
        CostAmount = costAmount;
        ValidateSalesSurcharge(salesSurchargePercent);
        SalesSurchargePercent = salesSurchargePercent;
        IsActive = true;
    }

    /// <summary>
    /// Aggiorna i dati descrittivi della finitura.
    /// </summary>
    /// <param name="code">Nuovo codice univoco.</param>
    /// <param name="name">Nuova descrizione.</param>
    /// <param name="type">Nuova tipologia di finitura.</param>
    /// <param name="side">Nuovo lato di applicazione.</param>
    /// <param name="colorReference">Nuovo riferimento colore opzionale.</param>
    /// <exception cref="DomainException">Se uno dei parametri non è valido.</exception>
    public void Update(string code, string name, FinishType type, FinishSide side, string? colorReference)
    {
        Code = ValidateCode(code);
        Name = ValidateName(name);
        Type = type;
        Side = side;
        ColorReference = ValidateColorReference(colorReference);
    }

    /// <summary>
    /// Imposta l'unità di costo e l'importo associato.
    /// </summary>
    /// <param name="unit">Unità di costo (PerMeter o PerKilogram).</param>
    /// <param name="amount">Importo del costo (≥ 0).</param>
    /// <exception cref="DomainException">Se i parametri non sono validi.</exception>
    public void SetCost(CostUnit unit, decimal amount)
    {
        ValidateCostUnit(unit);
        ValidateCostAmount(amount);
        CostUnit = unit;
        CostAmount = amount;
    }

    /// <summary>
    /// Imposta la maggiorazione di vendita in percentuale.
    /// </summary>
    /// <param name="percent">Percentuale di maggiorazione (0–1000).</param>
    /// <exception cref="DomainException">Se la percentuale non è valida.</exception>
    public void SetSalesSurcharge(decimal percent)
    {
        ValidateSalesSurcharge(percent);
        SalesSurchargePercent = percent;
    }

    /// <summary>
    /// Attiva la finitura nel catalogo.
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Disattiva la finitura nel catalogo.
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Calcola il costo della finitura per un profilo di una data lunghezza.
    /// </summary>
    /// <param name="lengthMeters">Lunghezza del profilo in metri (≥ 0).</param>
    /// <param name="weightKgPerMeter">Peso del profilo in kg per metro lineare (≥ 0).</param>
    /// <returns>Costo della finitura arrotondato a 4 decimali.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Se lengthMeters o weightKgPerMeter sono negativi.</exception>
    public decimal CalculateCost(decimal lengthMeters, decimal weightKgPerMeter)
    {
        if (lengthMeters < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lengthMeters), lengthMeters, "La lunghezza non può essere negativa.");
        }

        if (weightKgPerMeter < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(weightKgPerMeter), weightKgPerMeter, "Il peso per metro non può essere negativo.");
        }

        decimal raw = CostUnit switch
        {
            CostUnit.PerMeter => lengthMeters * CostAmount,
            CostUnit.PerKilogram => lengthMeters * weightKgPerMeter * CostAmount,
            _ => throw new DomainException($"L'unità di costo '{CostUnit}' non è supportata per il calcolo del costo della finitura.")
        };

        return Math.Round(raw, 4, MidpointRounding.AwayFromZero);
    }

    private static string ValidateCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("Il codice della finitura è obbligatorio.");
        }

        var trimmed = code.Trim().ToUpperInvariant();

        if (trimmed.Length > MaxCodeLength)
        {
            throw new DomainException($"Il codice della finitura non può superare {MaxCodeLength} caratteri.");
        }

        return trimmed;
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Il nome della finitura è obbligatorio.");
        }

        var trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            throw new DomainException($"Il nome della finitura non può superare {MaxNameLength} caratteri.");
        }

        return trimmed;
    }

    private static string? ValidateColorReference(string? colorReference)
    {
        if (string.IsNullOrWhiteSpace(colorReference))
        {
            return null;
        }

        var trimmed = colorReference.Trim();

        if (trimmed.Length > MaxColorReferenceLength)
        {
            throw new DomainException($"Il riferimento colore non può superare {MaxColorReferenceLength} caratteri.");
        }

        return trimmed;
    }

    private static void ValidateCostUnit(CostUnit unit)
    {
        if (unit is not (CostUnit.PerMeter or CostUnit.PerKilogram))
        {
            throw new DomainException("L'unità di costo della finitura deve essere PerMeter o PerKilogram.");
        }
    }

    private static void ValidateCostAmount(decimal amount)
    {
        if (amount < 0)
        {
            throw new DomainException("Il costo della finitura non può essere negativo.");
        }
    }

    private static void ValidateSalesSurcharge(decimal percent)
    {
        if (percent < 0 || percent > MaxSalesSurchargePercent)
        {
            throw new DomainException($"La maggiorazione di vendita deve essere compresa tra 0 e {MaxSalesSurchargePercent}.");
        }
    }
}
