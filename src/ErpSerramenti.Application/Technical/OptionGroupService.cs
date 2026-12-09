using ErpSerramenti.Domain.Common;
using ErpSerramenti.Domain.Technical;

namespace ErpSerramenti.Application.Technical;

/// <summary>
/// Servizio applicativo per la gestione dei gruppi di opzioni.
/// </summary>
public sealed class OptionGroupService
{
    private readonly IOptionGroupRepository repository;

    /// <summary>
    /// Costruttore del servizio gruppi di opzioni.
    /// </summary>
    /// <param name="repository">Repository dei gruppi di opzioni.</param>
    public OptionGroupService(IOptionGroupRepository repository)
    {
        this.repository = repository;
    }

    /// <summary>
    /// Elenca i gruppi di opzioni ordinati per codice.
    /// </summary>
    /// <param name="includeInactive">Se includere anche i gruppi disattivati.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Lista dei gruppi di opzioni.</returns>
    public Task<IReadOnlyList<OptionGroup>> ListAsync(bool includeInactive, CancellationToken ct)
        => repository.ListAsync(includeInactive, ct);

    /// <summary>
    /// Ottiene un gruppo di opzioni per identificativo.
    /// </summary>
    /// <param name="id">Identificativo del gruppo di opzioni.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il gruppo di opzioni, o null se non trovato.</returns>
    public Task<OptionGroup?> GetAsync(int id, CancellationToken ct)
        => repository.GetAsync(id, ct);

    /// <summary>
    /// Crea un nuovo gruppo di opzioni.
    /// </summary>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="isRequired">Se il gruppo è obbligatorio.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il gruppo di opzioni creato.</returns>
    /// <exception cref="DomainException">Se il codice è già in uso.</exception>
    public async Task<OptionGroup> CreateAsync(string code, string name, bool isRequired, CancellationToken ct)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, null, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        var optionGroup = new OptionGroup(normalizedCode, name, isRequired);

        await repository.AddAsync(optionGroup, ct);
        await repository.SaveChangesAsync(ct);

        return optionGroup;
    }

    /// <summary>
    /// Aggiorna un gruppo di opzioni esistente.
    /// </summary>
    /// <param name="id">Identificativo del gruppo di opzioni.</param>
    /// <param name="code">Codice.</param>
    /// <param name="name">Nome.</param>
    /// <param name="isRequired">Se il gruppo è obbligatorio.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il gruppo di opzioni aggiornato.</returns>
    /// <exception cref="DomainException">Se il gruppo non esiste o il codice è duplicato.</exception>
    public async Task<OptionGroup> UpdateAsync(int id, string code, string name, bool isRequired, CancellationToken ct)
    {
        var optionGroup = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Gruppo di opzioni non trovato.");

        var normalizedCode = code.Trim().ToUpperInvariant();

        if (await repository.CodeExistsAsync(normalizedCode, id, ct))
        {
            throw new DomainException($"Il codice {normalizedCode} è già usato.");
        }

        optionGroup.Update(normalizedCode, name, isRequired);

        await repository.SaveChangesAsync(ct);

        return optionGroup;
    }

    /// <summary>
    /// Carica, modifica e salva un gruppo di opzioni tramite un'azione di modifica.
    /// </summary>
    /// <param name="id">Identificativo del gruppo di opzioni.</param>
    /// <param name="edit">Azione di modifica.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Il gruppo di opzioni modificato.</returns>
    /// <exception cref="DomainException">Se il gruppo non esiste.</exception>
    public async Task<OptionGroup> EditAsync(int id, Action<OptionGroup> edit, CancellationToken ct)
    {
        var optionGroup = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Gruppo di opzioni non trovato.");

        edit(optionGroup);

        await repository.SaveChangesAsync(ct);

        return optionGroup;
    }

    /// <summary>
    /// Attiva o disattiva un gruppo di opzioni.
    /// </summary>
    /// <param name="id">Identificativo del gruppo di opzioni.</param>
    /// <param name="active">Stato desiderato.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <exception cref="DomainException">Se il gruppo non esiste.</exception>
    public async Task SetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var optionGroup = await repository.GetAsync(id, ct)
            ?? throw new DomainException("Gruppo di opzioni non trovato.");

        if (active)
        {
            optionGroup.Activate();
        }
        else
        {
            optionGroup.Deactivate();
        }

        await repository.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Elimina un gruppo di opzioni. Se non trovato non esegue operazioni.
    /// </summary>
    /// <param name="id">Identificativo del gruppo di opzioni.</param>
    /// <param name="ct">Token di annullamento.</param>
    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var optionGroup = await repository.GetAsync(id, ct);

        if (optionGroup is null)
        {
            return;
        }

        repository.Remove(optionGroup);
        await repository.SaveChangesAsync(ct);
    }
}
