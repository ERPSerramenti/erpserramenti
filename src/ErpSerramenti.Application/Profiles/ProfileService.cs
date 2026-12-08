using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Servizio applicativo per la gestione dei profili.
/// </summary>
public sealed class ProfileService
{
    private readonly IProfileRepository profiles;
    private readonly IProfileSystemRepository systems;
    private readonly ISectionImporter importer;

    /// <summary>
    /// Costruttore del servizio profili.
    /// </summary>
    /// <param name="profiles">Repository dei profili.</param>
    /// <param name="systems">Repository dei sistemi di profilati.</param>
    /// <param name="importer">Importer di sezioni DXF.</param>
    public ProfileService(IProfileRepository profiles, IProfileSystemRepository systems, ISectionImporter importer)
    {
        this.profiles = profiles;
        this.systems = systems;
        this.importer = importer;
    }

    /// <summary>
    /// Elenca i profili di un sistema ordinati per codice.
    /// </summary>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="includeInactive">Se includere anche i profili disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei profili.</returns>
    public Task<IReadOnlyList<Profile>> ListBySystemAsync(int systemId, bool includeInactive, CancellationToken ct)
        => profiles.ListBySystemAsync(systemId, includeInactive, ct);

    /// <summary>
    /// Recupera un profilo per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il profilo trovato, oppure <c>null</c>.</returns>
    public Task<Profile?> GetAsync(int id, CancellationToken ct)
        => profiles.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo profilo.
    /// </summary>
    /// <param name="systemId">Identificativo del sistema.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il profilo creato.</returns>
    /// <exception cref="DomainException">Se il sistema non esiste o il codice è duplicato.</exception>
    public async Task<Profile> CreateAsync(int systemId, ProfileInput input, CancellationToken ct)
    {
        _ = await systems.GetAsync(systemId, ct)
            ?? throw new DomainException("Sistema non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await profiles.CodeExistsAsync(systemId, normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato in questo sistema.");
        }

        var profile = new Profile(systemId, normalizedCode, input.Description, input.Role);
        profile.SetDimensions(input.Dimensions);
        profile.SetWeight(input.WeightKgPerMeter);
        profile.SetBar(input.BarLengthMm, input.WeldAllowanceMm);

        await profiles.AddAsync(profile, ct);
        await profiles.SaveChangesAsync(ct);

        return profile;
    }

    /// <summary>
    /// Aggiorna un profilo esistente.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="input">Dati di ingresso.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il profilo aggiornato.</returns>
    /// <exception cref="DomainException">Se il profilo non esiste o il codice è duplicato.</exception>
    public async Task<Profile> UpdateAsync(int id, ProfileInput input, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(id, ct)
            ?? throw new DomainException("Profilo non trovato.");

        var normalizedCode = input.Code.Trim().ToUpperInvariant();

        if (await profiles.CodeExistsAsync(profile.SystemId, normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato in questo sistema.");
        }

        profile.Update(normalizedCode, input.Description, input.Role);

        if (profile.Dimensions != input.Dimensions)
        {
            profile.SetDimensions(input.Dimensions);
        }

        profile.SetWeight(input.WeightKgPerMeter);
        profile.SetBar(input.BarLengthMm, input.WeldAllowanceMm);

        await profiles.SaveChangesAsync(ct);

        return profile;
    }

    /// <summary>
    /// Conferma le quote dimensionali di un profilo.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il profilo non esiste.</exception>
    public async Task ConfirmDimensionsAsync(int id, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(id, ct)
            ?? throw new DomainException("Profilo non trovato.");

        profile.ConfirmDimensions();
        await profiles.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Importa la sezione DXF e la allega al profilo.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="fileName">Nome del file.</param>
    /// <param name="content">Contenuto del file.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il risultato dell'importazione della sezione.</returns>
    /// <exception cref="DomainException">Se il profilo non esiste o l'import fallisce.</exception>
    public async Task<SectionImportResult> AttachSectionAsync(int id, string fileName, byte[] content, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(id, ct)
            ?? throw new DomainException("Profilo non trovato.");

        var result = importer.Import(fileName, content);
        profile.AttachSection(fileName, content, result.SvgPath);
        await profiles.SaveChangesAsync(ct);

        return result;
    }

    /// <summary>
    /// Attiva o disattiva un profilo.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il profilo non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(id, ct)
            ?? throw new DomainException("Profilo non trovato.");

        if (active)
        {
            profile.Activate();
        }
        else
        {
            profile.Deactivate();
        }

        await profiles.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un profilo. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del profilo.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var profile = await profiles.GetAsync(id, ct);

        if (profile is null)
        {
            return;
        }

        profiles.Remove(profile);
        await profiles.SaveChangesAsync(ct);
    }
}
