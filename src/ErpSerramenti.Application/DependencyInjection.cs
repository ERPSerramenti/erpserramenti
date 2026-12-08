using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Profiles;
using Microsoft.Extensions.DependencyInjection;

namespace ErpSerramenti.Application;

/// <summary>
/// Metodi di estensione per la registrazione dei servizi dell'applicazione nel container DI.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra i servizi dell'Application layer nel container DI.
    /// </summary>
    /// <param name="services">La collezione di servizi.</param>
    /// <returns>La stessa collezione per concatenamento.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<ICurrentUser, CurrentUser>();
        services.AddScoped<AuthService>();
        services.AddScoped<ArticleService>();
        services.AddScoped<CostRuleService>();
        services.AddScoped<FinishService>();
        services.AddScoped<GlassService>();
        services.AddScoped<PartyService>();
        services.AddScoped<PaymentTermService>();
        services.AddScoped<ProfileSystemService>();
        services.AddScoped<ProfileService>();
        return services;
    }
}
