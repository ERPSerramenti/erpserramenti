using ErpSerramenti.Application.Assistant;
using ErpSerramenti.Application.Catalog;
using ErpSerramenti.Application.Identity;
using ErpSerramenti.Application.Parties;
using ErpSerramenti.Application.Positions;
using ErpSerramenti.Application.Sales;
using ErpSerramenti.Application.Profiles;
using ErpSerramenti.Application.Technical;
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
        services.AddScoped<UserAdminService>();
        services.AddScoped<ArticleService>();
        services.AddScoped<CostRuleService>();
        services.AddScoped<FinishService>();
        services.AddScoped<CostSettingsService>();
        services.AddScoped<GlassService>();
        services.AddScoped<PartyService>();
        services.AddScoped<PaymentTermService>();
        services.AddScoped<ProfileSystemService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<OpeningTypeService>();
        services.AddScoped<OptionGroupService>();
        services.AddScoped<HardwareSheetService>();
        services.AddScoped<OpeningService>();
        services.AddScoped<PositionPrintDetailBuilder>();
        services.AddScoped<ErpSerramenti.Application.Production.CuttingReportService>();
        services.AddScoped<ErpSerramenti.Application.Production.GlassReportService>();
        services.AddScoped<ErpSerramenti.Application.Production.AccessoryReportService>();
        services.AddScoped<ErpSerramenti.Application.Production.ArcReportService>();
        services.AddScoped<AccessoryService>();
        services.AddScoped<PositionCalculationService>();
        services.AddScoped<Sales.PriceListService>();
        services.AddScoped<Sales.PositionPricingService>();
        services.AddScoped<Sales.SalesDocumentService>();
        services.AddScoped<Sales.CostAnalysisService>();
        services.AddScoped<Sales.TradeProductService>();
        services.AddScoped<Sales.TradeProductCategoryService>();
        services.AddScoped<Sales.TradeProductImageService>();
        services.AddScoped<Sales.SalesDocumentPrintService>();
        services.AddAssistantTools();
        return services;
    }

    /// <summary>
    /// Registra gli strumenti che l'assistente AI può usare e il loro registro.
    /// </summary>
    private static void AddAssistantTools(this IServiceCollection services)
    {
        services.AddScoped<IAssistantToolProvider, CustomerTools>();
        services.AddScoped<IAssistantToolProvider, CatalogTools>();
        services.AddScoped<IAssistantToolProvider, SalesTools>();
        services.AddScoped<IAssistantToolProvider, PriceListTools>();
        services.AddScoped<IAssistantToolProvider, CostTools>();
        services.AddScoped<IAssistantToolProvider, TechnicalTools>();
        services.AddScoped<IAssistantToolProvider, AccessoryTools>();
        services.AddScoped<IAssistantToolProvider, ProfileTools>();
        services.AddScoped<IAssistantToolProvider, NavigationTools>();
        services.AddScoped<AssistantChatService>();
        services.AddScoped<AssistantToolRegistry>();
        services.AddScoped<AiSettingsService>();
    }
}
