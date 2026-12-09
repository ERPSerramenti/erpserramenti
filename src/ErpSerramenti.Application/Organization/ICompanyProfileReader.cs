using ErpSerramenti.Domain.Organization;

namespace ErpSerramenti.Application.Organization;

/// <summary>
/// Lettura del profilo aziendale.
/// </summary>
public interface ICompanyProfileReader
{
    /// <summary>Restituisce il profilo aziendale, o null se non configurato.</summary>
    Task<CompanyProfile?> GetAsync(CancellationToken ct);
}
