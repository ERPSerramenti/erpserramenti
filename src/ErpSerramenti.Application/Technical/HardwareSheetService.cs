using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione delle schede ferramenta.
/// </summary>
public sealed class HardwareSheetService
{
    private readonly IHardwareSheetRepository repository;
    private readonly IOpeningRepository openings;

    /// <summary>
    /// Costruttore del servizio schede ferramenta.
    /// </summary>
    /// <param name="repository">Repository delle schede ferramenta.</param>
    /// <param name="openings">Repository delle aperture.</param>
    public HardwareSheetService(IHardwareSheetRepository repository, IOpeningRepository openings)
    {
        this.repository = repository;
        this.openings = openings;
    }

    /// <summary>
    /// Elenca le schede ferramenta ordinate per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche le schede disattivate.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle schede ferramenta.</returns>
    public Task<IReadOnlyList<HardwareSheet>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene una scheda ferramenta per identificativo.
    /// </summary>
    /// <param name="id">Identificativo della scheda ferramenta.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La scheda ferramenta, o null se non trovata.</returns>
    public Task<HardwareSheet?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea una nuova scheda ferramenta.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="systemId">Identificativo del sistema (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La scheda ferramenta creata.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<HardwareSheet> CreateAsync(string code, string name, int? systemId, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato da un'altra scheda.");
        }

        var sheet = new HardwareSheet(normalizedCode, name, systemId);

        await repository.AddAsync(sheet, ct);
        await repository.SaveChangesAsync(ct);

        return sheet;
    }

    /// <summary>
    /// Aggiorna una scheda ferramenta esistente.
    /// </summary>
    /// <param name="id">Identificativo della scheda ferramenta.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="systemId">Identificativo del sistema (opzionale).</param>
    /// <param name="kind">Tipo di connessione.</param>
    /// <param name="providerName">Nome del provider (opzionale).</param>
    /// <param name="address">Indirizzo (opzionale).</param>
    /// <param name="externalCode">Codice esterno (opzionale).</param>
    /// <param name="accessKey">Chiave di accesso (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La scheda ferramenta aggiornata.</returns>
    /// <exception cref="DomainException">Se la scheda non esiste o il codice è duplicato.</exception>
    public async Task<HardwareSheet> UpdateAsync(
        int id,
        string code,
        string name,
        int? systemId,
        HardwareConnectionKind kind,
        string? providerName,
        string? address,
        string? externalCode,
        string? accessKey,
        CancellationToken ct)
    {
        var sheet = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Scheda ferramenta non trovata.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato da un'altra scheda.");
        }

        sheet.Update(normalizedCode, name, systemId);
        sheet.SetConnection(kind, providerName, address, externalCode, accessKey);

        await repository.SaveChangesAsync(ct);

        return sheet;
    }

    /// <summary>
    /// Attiva o disattiva una scheda ferramenta.
    /// </summary>
    /// <param name="id">Identificativo della scheda ferramenta.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se la scheda non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var sheet = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Scheda ferramenta non trovata.");

        if (active)
        {
            sheet.Activate();
        }
        else
        {
            sheet.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina una scheda ferramenta. Se non trovata non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo della scheda ferramenta.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var sheet = await repository.GetAsync(id, ct);

        if (sheet is null)
        {
            return;
        }

        repository.Remove(sheet);
        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Importa gli articoli da un file CSV nella scheda ferramenta specificata.
    /// </summary>
    /// <param name="sheetId">Identificativo della scheda ferramenta.</param>
    /// <param name="csvText">Contenuto del file CSV.</param>
    /// <param name="fileName">Nome del file sorgente (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il risultato dell'importazione.</returns>
    /// <exception cref="DomainException">Se la scheda non esiste.</exception>
    public async Task<HardwareCsvResult> ImportCsvAsync(int sheetId, string csvText, string? fileName, CancellationToken ct)
    {
        var sheet = await repository.GetAsync(sheetId, ct)
            ?? throw new DomainException("Scheda ferramenta non trovata.");

        var allTypes = await openings.ListAsync(true, ct);

        var nameToId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var ot in allTypes)
        {
            nameToId.TryAdd(ot.Name, ot.Id);
            nameToId.TryAdd(ot.Code, ot.Id);
        }

        var result = HardwareCsvParser.Parse(csvText, nameToId);

        if (result.Errors.Count > 0)
        {
            return result;
        }

        if (result.Items.Count == 0)
        {
            return new HardwareCsvResult(
                result.Items,
                ["Il file non contiene articoli."],
                result.UnknownOpeningNames);
        }

        sheet.ReplaceItems(result.Items, Path.GetFileName(fileName ?? ""), DateTime.UtcNow);
        await repository.SaveChangesAsync(ct);

        return result;
    }

    /// <summary>
    /// Trova la scheda ferramenta attiva per un tipo di apertura e sistema.
    /// Se viene fornito un identificativo di scheda preferita, la restituisce se esiste ed è attiva.
    /// Altrimenti cerca tra le schede attive che coprono la tipologia, preferendo quella con SystemId corrispondente.
    /// </summary>
    /// <param name="openingIds">Aperture (ante) della tipologia.</param>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="preferredSheetId">Identificativo della scheda preferita (opzionale).</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>La scheda ferramenta trovata, o null.</returns>
    public async Task<HardwareSheet?> FindForAsync(
        IReadOnlyCollection<int> openingIds,
        int systemId,
        int? preferredSheetId,
        CancellationToken ct)
    {
        if (preferredSheetId.HasValue)
        {
            var preferred = await repository.GetAsync(preferredSheetId.Value, ct);
            if (preferred is not null && preferred.IsActive)
            {
                return preferred;
            }
        }

        var allSheets = await repository.ListAsync(false, ct);

        var covering = allSheets
            .Where(s => s.IsActive && openingIds.Any(s.Covers))
            .OrderByDescending(s => openingIds.Count(s.Covers))
            .ToList();

        var withSystem = covering.FirstOrDefault(s => s.SystemId == systemId);
        if (withSystem is not null)
        {
            return withSystem;
        }

        return covering.FirstOrDefault(s => s.SystemId is null);
    }

    /// <summary>
    /// Elenca le schede ferramenta attive che coprono la tipologia indicata
    /// e che hanno SystemId nullo o uguale al sistema specificato.
    /// </summary>
    /// <param name="openingIds">Aperture (ante) della tipologia.</param>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista delle schede ferramenta pertinenti.</returns>
    public async Task<IReadOnlyList<HardwareSheet>> ListForAsync(
        IReadOnlyCollection<int> openingIds,
        int systemId,
        CancellationToken ct)
    {
        var allSheets = await repository.ListAsync(false, ct);

        return allSheets
            .Where(s => s.IsActive
                        && openingIds.Any(s.Covers)
                        && (s.SystemId is null || s.SystemId == systemId))
            .ToList();
    }
}
