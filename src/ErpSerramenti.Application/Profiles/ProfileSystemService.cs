using ErpSerramenti.Application.Parties;
using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Profiles;

namespace ErpSerramenti.Application.Profiles;

/// <summary>
/// Servizio applicativo per la gestione dei sistemi di profilati.
/// </summary>
public sealed class ProfileSystemService
{
    private readonly IProfileSystemRepository systems;
    private readonly IPartyRepository parties;

    /// <summary>
    /// Costruttore del servizio sistemi di profilati.
    /// </summary>
    /// <param name="systems">Repository dei sistemi di profilati.</param>
    /// <param name="parties">Repository dei soggetti (per verifica produttore).</param>
    public ProfileSystemService(IProfileSystemRepository systems, IPartyRepository parties)
    {
        this.systems = systems;
        this.parties = parties;
    }

    /// <summary>
    /// Elenca i sistemi di profilati ordinati per nome.
    /// </summary>
    /// <param name="manufacturerId">Filtro opzionale per produttore.</param>
    /// <param name="includeInactive">Se includere anche i sistemi disattivi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei sistemi.</returns>
    public Task<IReadOnlyList<ProfileSystem>> ListAsync(int? manufacturerId, bool includeInactive, CancellationToken ct)
        => systems.ListAsync(manufacturerId, includeInactive, ct);

    /// <summary>
    /// Crea un nuovo sistema di profilati.
    /// </summary>
    /// <param name="manufacturerId">Identificativo del produttore.</param>
    /// <param name="name">Nome del sistema.</param>
    /// <param name="material">Materiale del sistema.</param>
    /// <param name="notes">Note opzionali.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il sistema creato.</returns>
    /// <exception cref="DomainException">Se il produttore non è un produttore di sistemi o il nome è duplicato.</exception>
    public async Task<ProfileSystem> CreateAsync(int manufacturerId, string name, ProfileMaterial material, string? notes, CancellationToken ct)
    {
        await EnsureManufacturerAsync(manufacturerId, ct);

        if (await systems.NameExistsAsync(manufacturerId, name, null, ct))
        {
            throw new DomainException($"Il nome \"{name}\" è già usato per questo produttore.");
        }

        var system = new ProfileSystem(manufacturerId, name, material);

        if (!string.IsNullOrWhiteSpace(notes))
        {
            system.Update(manufacturerId, name, material, notes);
        }

        await systems.AddAsync(system, ct);
        await systems.SaveChangesAsync(ct);

        return system;
    }

    /// <summary>
    /// Aggiorna un sistema di profilati esistente.
    /// </summary>
    /// <param name="id">Identificativo del sistema.</param>
    /// <param name="manufacturerId">Identificativo del produttore.</param>
    /// <param name="name">Nome del sistema.</param>
    /// <param name="material">Materiale del sistema.</param>
    /// <param name="notes">Note opzionali.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il sistema aggiornato.</returns>
    /// <exception cref="DomainException">Se il sistema non esiste, il produttore non è valido o il nome è duplicato.</exception>
    public async Task<ProfileSystem> UpdateAsync(int id, int manufacturerId, string name, ProfileMaterial material, string? notes, CancellationToken ct)
    {
        var system = await systems.GetAsync(id, ct)
            ?? throw new DomainException("Sistema non trovato.");

        await EnsureManufacturerAsync(manufacturerId, ct);

        if (await systems.NameExistsAsync(manufacturerId, name, id, ct))
        {
            throw new DomainException($"Il nome \"{name}\" è già usato per questo produttore.");
        }

        system.Update(manufacturerId, name, material, notes);
        await systems.SaveChangesAsync(ct);

        return system;
    }

    /// <summary>
    /// Attiva o disattiva un sistema di profilati.
    /// </summary>
    /// <param name="id">Identificativo del sistema.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il sistema non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var system = await systems.GetAsync(id, ct)
            ?? throw new DomainException("Sistema non trovato.");

        if (active)
        {
            system.Activate();
        }
        else
        {
            system.Deactivate();
        }

        await systems.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un sistema di profilati. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del sistema.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var system = await systems.GetAsync(id, ct);

        if (system is null)
        {
            return;
        }

        systems.Remove(system);
        await systems.SaveChangesAsync(ct);
    }

    private async Task EnsureManufacturerAsync(int manufacturerId, CancellationToken ct)
    {
        var party = await parties.GetAsync(manufacturerId, ct)
            ?? throw new DomainException("Il soggetto indicato non è un produttore di sistemi.");

        if (!party.IsSystemManufacturer)
        {
            throw new DomainException("Il soggetto indicato non è un produttore di sistemi.");
        }
    }
}
