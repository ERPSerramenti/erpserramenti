using ErpSerramenti.Application.Abstractions;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
using ErpSerramenti.Infrastructure.Catalog;
using ErpSerramenti.Infrastructure.Identity;
using ErpSerramenti.Infrastructure.Parties;
using ErpSerramenti.Infrastructure.Persistence;
using ErpSerramenti.Infrastructure.Profiles;
using ErpSerramenti.Infrastructure.Technical;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ErpSerramenti.Infrastructure;

/// <summary>
/// Metodi di registrazione dei servizi di infrastruttura nel contenitore DI.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registra i servizi di infrastruttura nel contenitore DI.
    /// </summary>
    /// <param name="services">La collezione di servizi DI.</param>
    /// <param name="options">Le opzioni di configurazione del database.</param>
    /// <returns>La collezione di servizi DI.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        DatabaseOptions options)
    {
        services.AddSingleton(options);

        services.AddDbContext<ErpDbContext>(o =>
        {
            switch (options.Provider)
            {
                case DatabaseProvider.PostgreSql:
                    o.UseNpgsql(options.ConnectionString);
                    break;
                case DatabaseProvider.Sqlite:
                    o.UseSqlite(options.ConnectionString, x => x.MigrationsAssembly(DatabaseOptions.SqliteMigrationsAssembly));
                    break;
                default:
                    throw new NotSupportedException(
                        $"Database provider '{options.Provider}' non supportato.");
            }
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IFinishRepository, FinishRepository>();
        services.AddScoped<ICostSettingsRepository, CostSettingsRepository>();
        services.AddScoped<ErpSerramenti.Application.Sales.ITradeProductRepository, ErpSerramenti.Infrastructure.Sales.TradeProductRepository>();
        services.AddScoped<ErpSerramenti.Application.Sales.ITradeProductCategoryRepository, ErpSerramenti.Infrastructure.Sales.TradeProductCategoryRepository>();
        services.AddScoped<ErpSerramenti.Application.Sales.ITradeProductImageRepository, ErpSerramenti.Infrastructure.Sales.TradeProductImageRepository>();
        services.AddSingleton<ErpSerramenti.Application.Sales.IImageResizer, Printing.SkiaImageResizer>();
        services.AddScoped<IArticleRepository, ArticleRepository>();
        services.AddScoped<IGlassRepository, GlassRepository>();
        services.AddScoped<ICostRuleRepository, CostRuleRepository>();
        services.AddScoped<IPartyRepository, PartyRepository>();
        services.AddScoped<IPaymentTermRepository, PaymentTermRepository>();
        services.AddScoped<IProfileSystemRepository, ProfileSystemRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddSingleton<ISectionImporter, AcadSectionImporter>();
        services.AddScoped<IOpeningTypeRepository, OpeningTypeRepository>();
        services.AddScoped<IOptionGroupRepository, OptionGroupRepository>();
        services.AddScoped<ErpSerramenti.Application.Sales.IPriceListRepository, Sales.PriceListRepository>();
        services.AddScoped<ErpSerramenti.Application.Sales.ISalesDocumentRepository, Sales.SalesDocumentRepository>();
        services.AddScoped<ErpSerramenti.Application.Organization.ICompanyProfileReader, Organization.CompanyProfileReader>();
        services.AddSingleton<ErpSerramenti.Application.Sales.ISalesDocumentPdfRenderer, Printing.MigraDocSalesDocumentRenderer>();
        services.AddSingleton<ErpSerramenti.Application.Production.ICuttingReportPdfRenderer, Printing.MigraDocCuttingReportRenderer>();
        services.AddSingleton<ErpSerramenti.Application.Production.IGlassReportPdfRenderer, Printing.MigraDocGlassReportRenderer>();
        services.AddSingleton<ErpSerramenti.Application.Production.IAccessoryReportPdfRenderer, Printing.MigraDocAccessoryReportRenderer>();
        services.AddSingleton<ErpSerramenti.Application.Production.IArcReportPdfRenderer, Printing.MigraDocArcReportRenderer>();
        services.AddScoped<IHardwareSheetRepository, HardwareSheetRepository>();
        services.AddScoped<IOpeningRepository, OpeningRepository>();
        services.AddScoped<IAccessoryRepository, AccessoryRepository>();
        services.AddSingleton<ErpSerramenti.Application.Assistant.IAiSettingsStore>(_ => new Assistant.JsonAiSettingsStore());
        services.AddSingleton<ErpSerramenti.Application.Assistant.IAiChatClientFactory, Assistant.AiChatClientFactory>();
        if (OperatingSystem.IsMacOS())
            services.AddSingleton<ErpSerramenti.Application.Assistant.ISecretStore, Assistant.MacKeychainSecretStore>();
        else if (OperatingSystem.IsWindows())
            services.AddSingleton<ErpSerramenti.Application.Assistant.ISecretStore, Assistant.DpapiSecretStore>();
        else
            services.AddSingleton<ErpSerramenti.Application.Assistant.ISecretStore, Assistant.FileSecretStore>();

        return services;
    }

    /// <summary>
    /// Inizializza il database applicando le migrazioni (PostgreSQL o SQLite).
    /// </summary>
    /// <param name="provider">Il provider di servizi.</param>
    /// <param name="ct">Token di annullamento.</param>
    /// <returns>Un task asincrono che rappresenta l'operazione.</returns>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider provider,
        CancellationToken ct = default)
    {
        using IServiceScope scope = provider.CreateScope();
        ErpDbContext db = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        DatabaseOptions options = scope.ServiceProvider.GetRequiredService<DatabaseOptions>();

        // Entrambi i database si aggiornano con le migrazioni, così passando a una versione nuova
        // del programma lo schema si aggiorna da solo (SQLite usa le sue in SqliteMigrations).
        await db.Database.MigrateAsync(ct);
    }
}
